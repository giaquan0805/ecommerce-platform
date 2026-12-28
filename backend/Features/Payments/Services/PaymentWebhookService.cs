using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Payments.Interfaces;
using ecommerce_platform.Infrastructure.Payments.Interfaces;
using Microsoft.EntityFrameworkCore;
using PayOS.Models;
using PayOS.Models.Webhooks;

namespace ecommerce_platform.Features.Payments.Services
{
    public class PaymentWebhookService : IPaymentWebhookService
    {
        private readonly AppDbContext _context;
        private readonly IPayOSService _payOSService;
        private readonly ILogger<PaymentWebhookService> _logger;

        public PaymentWebhookService(
            AppDbContext context,
            IPayOSService payOSService,
            ILogger<PaymentWebhookService> logger)
        {
            _context = context;
            _payOSService = payOSService;
            _logger = logger;
        }

        public async Task HandlePayOSWebhookAsync(Webhook webhook)
        {
            WebhookData data;

            // Xác thực chữ ký Webhook
            try
            {
                data = await _payOSService
                    .VerifyWebhookAsync(webhook);
            }
            catch (Exception)
            {
                throw new BadRequestException(
                    "Invalid PayOS webhook signature.");
            }

            if (!webhook.Success ||
                webhook.Code != "00" ||
                data.Code != "00")
            {
                return;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Xác định Shop nếu đây là giao dịch mua gói AI
            var aiShopId = await _context.PaymentTransactions
                .AsNoTracking()
                .Where(t =>
                    t.OrderCode == data.OrderCode &&
                    t.AIPackagePaymentId != null)
                .Select(t =>
                    (long?)t.AIPackagePayment!.Subscription!.ShopId)
                .SingleOrDefaultAsync();

            // Lock Shop trước PaymentTransaction
            if (aiShopId.HasValue)
            {
                var shops = await _context.Shops
                    .FromSqlInterpolated($"""
                        SELECT *
                        FROM "Shops"
                        WHERE "Id" = {aiShopId.Value}
                        FOR UPDATE
                        """)
                    .AsNoTracking()
                    .ToListAsync();

                if (shops.Count == 0)
                {
                    throw new NotFoundException("Shop not found.");
                }
            }

            // Lock giao dịch
            var transactions = await _context.PaymentTransactions
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "PaymentTransactions"
                    WHERE "OrderCode" = {data.OrderCode}
                    FOR UPDATE
                    """)
                .ToListAsync();

            var paymentTransaction =
                transactions.SingleOrDefault();

            // PayOS có thể gửi dữ liệu mẫu để kiểm tra Webhook
            if (paymentTransaction == null)
            {
                _logger.LogWarning(
                    "Unknown PayOS order code: {OrderCode}",
                    data.OrderCode);

                return;
            }

            if (paymentTransaction.Provider != PaymentProvider.PayOS)
            {
                throw new ConflictException(
                    "Invalid payment provider.");
            }

            // Kiểm tra số tiền và thông tin giao dịch
            if (paymentTransaction.Amount != data.Amount ||
                data.Currency != "VND" ||
                string.IsNullOrWhiteSpace(data.PaymentLinkId) ||
                string.IsNullOrWhiteSpace(data.Reference) ||
                data.Reference.Length > 150 ||
                data.PaymentLinkId.Length > 150)
            {
                throw new ConflictException(
                    "Payment information mismatch.");
            }

            if (paymentTransaction.PaymentLinkId != null &&
                paymentTransaction.PaymentLinkId != data.PaymentLinkId)
            {
                throw new ConflictException(
                    "Payment link mismatch.");
            }

            // Xử lý Webhook gửi lặp lại
            if (paymentTransaction.Status ==
                PaymentTransactionStatus.Paid)
            {
                if (paymentTransaction.TransactionReference ==
                    data.Reference)
                {
                    return;
                }

                throw new ConflictException(
                    "Payment has already been completed.");
            }

            if (paymentTransaction.Status !=
                PaymentTransactionStatus.Pending)
            {
                throw new ConflictException(
                    "Invalid payment transaction status.");
            }

            // Đối soát trực tiếp với PayOS
            var paymentLink = await _payOSService
                .GetPaymentLinkAsync(data.OrderCode);

            if (paymentLink.Id != data.PaymentLinkId ||
                paymentLink.OrderCode != data.OrderCode ||
                paymentLink.Amount != paymentTransaction.Amount ||
                paymentLink.AmountPaid != paymentTransaction.Amount ||
                paymentLink.AmountRemaining != 0 ||
                !string.Equals(
                    paymentLink.Status.ToString(),
                    "PAID",
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(
                    "PayOS payment has not been verified.");
            }

            // Xử lý thanh toán đơn hàng
            if (paymentTransaction.CheckoutId.HasValue)
            {
                var checkout = await _context.Checkouts
                    .Include(c => c.Orders)
                        .ThenInclude(o => o.Payment)
                    .FirstOrDefaultAsync(
                        c => c.Id == paymentTransaction.CheckoutId.Value);

                if (checkout == null)
                {
                    throw new NotFoundException(
                        "Checkout not found.");
                }

                if (checkout.PaymentMethod != PaymentMethod.PayOS ||
                    checkout.TotalAmount != paymentTransaction.Amount ||
                    checkout.Orders.Count == 0 ||
                    checkout.Orders.Sum(o => o.TotalAmount) !=
                        checkout.TotalAmount)
                {
                    throw new ConflictException(
                        "Invalid checkout information.");
                }

                var now = DateTime.UtcNow;

                foreach (var order in checkout.Orders)
                {
                    var payment = order.Payment;

                    if (order.Status != OrderStatus.Pending ||
                        payment == null ||
                        payment.Method != PaymentMethod.PayOS ||
                        payment.Status != PaymentStatus.Pending ||
                        payment.Amount != order.TotalAmount)
                    {
                        throw new ConflictException(
                            "Invalid order payment information.");
                    }

                    payment.Status = PaymentStatus.Paid;
                    payment.PaidAt = now;
                }

                paymentTransaction.Status =
                    PaymentTransactionStatus.Paid;

                paymentTransaction.PaymentLinkId =
                    data.PaymentLinkId;

                paymentTransaction.TransactionReference =
                    data.Reference;

                paymentTransaction.PaidAt = now;
                paymentTransaction.UpdatedAt = now;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return;
            }

            // Xử lý thanh toán gói AI
            if (paymentTransaction.AIPackagePaymentId.HasValue)
            {
                var subscription = await _context.ShopAISubscriptions
                    .Include(s => s.Payment)
                    .Include(s => s.Usage)
                    .FirstOrDefaultAsync(s =>
                        s.Payment != null &&
                        s.Payment.Id ==
                            paymentTransaction.AIPackagePaymentId.Value);

                if (subscription == null)
                {
                    throw new NotFoundException(
                        "AI subscription not found.");
                }

                var payment = subscription.Payment;

                if (subscription.ShopId != aiShopId ||
                    subscription.Status !=
                        ShopAISubscriptionStatus.PendingPayment ||
                    payment == null ||
                    payment.Status != AIPackagePaymentStatus.Pending ||
                    subscription.Usage != null)
                {
                    throw new ConflictException(
                        "Invalid subscription payment status.");
                }

                if (subscription.Price <= 0 ||
                    subscription.TotalCredits <= 0 ||
                    subscription.DurationDays < 1 ||
                    subscription.DurationDays > 365 ||
                    payment.Amount != subscription.Price ||
                    payment.Amount != paymentTransaction.Amount)
                {
                    throw new ConflictException(
                        "Invalid subscription payment information.");
                }

                var now = DateTime.UtcNow;

                // Cập nhật Payment
                payment.Status = AIPackagePaymentStatus.Paid;
                payment.TransactionReference = data.Reference;
                payment.PaidAt = now;
                payment.ConfirmedByUserId = null;
                payment.Note = "Payment verified by PayOS.";

                // Kích hoạt gói AI
                subscription.Status = ShopAISubscriptionStatus.Active;
                subscription.StartDate = now;
                subscription.EndDate =
                    now.AddDays(subscription.DurationDays);

                // Khởi tạo lượt sử dụng AI
                subscription.Usage = new ShopAIUsage
                {
                    ShopAISubscriptionId = subscription.Id,
                    UsedCount = 0,
                    ReservedCount = 0,
                    CreatedAt = now
                };

                // Cập nhật PaymentTransaction
                paymentTransaction.Status =
                    PaymentTransactionStatus.Paid;

                paymentTransaction.PaymentLinkId =
                    data.PaymentLinkId;

                paymentTransaction.TransactionReference =
                    data.Reference;

                paymentTransaction.PaidAt = now;
                paymentTransaction.UpdatedAt = now;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return;
            }

            throw new ConflictException(
                "Unsupported payment target.");
        }
    }
}