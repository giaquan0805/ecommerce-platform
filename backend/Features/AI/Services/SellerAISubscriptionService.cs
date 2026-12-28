using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Helpers;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.AI.DTOs.Subscriptions;
using ecommerce_platform.Features.AI.Interfaces;
using ecommerce_platform.Infrastructure.Payments.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ecommerce_platform.Features.AI.Services
{
    public class SellerAISubscriptionService
        : ISellerAISubscriptionService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IPayOSService _payOSService;

        public SellerAISubscriptionService(
            AppDbContext context,
            IConfiguration configuration,
            IPayOSService payOSService)
        {
            _context = context;
            _configuration = configuration;
            _payOSService = payOSService;
        }

        // CREATE SUBSCRIPTION
        public async Task<AISubscriptionResponse> CreateSubscriptionAsync(
            string userId,
            long shopId,
            CreateAISubscriptionRequest request)
        {
            if (request.AIPackageId <= 0)
            {
                throw new BadRequestException(
                    "Invalid AI package ID.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var shop = await LockShopAsync(userId, shopId);

            if (shop.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can purchase AI packages.");
            }

            var package = await LockPackageAsync(
                request.AIPackageId);

            if (!package.IsActive)
            {
                throw new BadRequestException(
                    "AI package is no longer available.");
            }

            if (package.Price <= 0 ||
                package.TotalCredits <= 0 ||
                package.DurationDays < 1 ||
                package.DurationDays > 365)
            {
                throw new ConflictException(
                    "AI package configuration is invalid.");
            }

            var enablePayOS = _configuration
                .GetValue<bool>("PayOS:EnableAISubscription");

            if (enablePayOS &&
                (package.Price > int.MaxValue ||
                 decimal.Truncate(package.Price) != package.Price))
            {
                throw new BadRequestException(
                    "Invalid AI package price for PayOS payment.");
            }

            var now = DateTime.UtcNow;

            await SynchronizeSubscriptionStatusAsync(shopId, now);

            var hasCurrentSubscription =
                await _context.ShopAISubscriptions
                    .AnyAsync(s =>
                        s.ShopId == shopId &&
                        (s.Status ==
                            ShopAISubscriptionStatus.Active ||
                         s.Status ==
                            ShopAISubscriptionStatus.PendingPayment));

            if (hasCurrentSubscription)
            {
                throw new ConflictException(
                    "The shop already has an active or pending subscription.");
            }

            var subscription = new ShopAISubscription
            {
                ShopId = shopId,
                AIPackageId = package.Id,

                // Package snapshot
                PackageName = package.Name,
                Price = package.Price,
                TotalCredits = package.TotalCredits,
                DurationDays = package.DurationDays,

                Status = ShopAISubscriptionStatus.PendingPayment,
                StartDate = null,
                EndDate = null,
                CreatedAt = now,

                Payment = new AIPackagePayment
                {
                    Amount = package.Price,
                    Status = AIPackagePaymentStatus.Pending,
                    CreatedAt = now
                }
            };

            if (enablePayOS)
            {
                subscription.Payment!.PaymentTransactions.Add(
                    new PaymentTransaction
                    {
                        Provider = PaymentProvider.PayOS,
                        OrderCode = PaymentOrderCodeGenerator.Generate(),
                        Amount = subscription.Price,
                        Status = PaymentTransactionStatus.Pending,
                        CreatedAt = now
                    });
            }

            _context.ShopAISubscriptions.Add(subscription);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                      pg.ConstraintName ==
                          "IX_ShopAISubscriptions_ShopId")
            {
                throw new ConflictException(
                    "The shop already has an active or pending subscription.");
            }

            var response = await GetSubscriptionByIdAsync(
                userId,
                shopId,
                subscription.Id);

            await transaction.CommitAsync();

            return response;
        }

        // GET CURRENT SUBSCRIPTION
        public async Task<AISubscriptionResponse?>
            GetCurrentSubscriptionAsync(
                string userId,
                long shopId)
        {
            await EnsureShopOwnershipAsync(userId, shopId);

            var now = DateTime.UtcNow;

            return await GetOwnedSubscriptionsQuery(userId, shopId)
                .Where(s =>
                    s.Status ==
                        ShopAISubscriptionStatus.PendingPayment ||
                    (s.Status ==
                        ShopAISubscriptionStatus.Active &&
                     s.EndDate > now &&
                     (s.Usage == null ||
                      s.Usage.UsedCount < s.TotalCredits)))
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(
                    AISubscriptionQueryHelper.CreateProjection(now))
                .FirstOrDefaultAsync();
        }

        // GET SUBSCRIPTION HISTORY
        public async Task<PagedResult<AISubscriptionResponse>>
            GetSubscriptionsAsync(
                string userId,
                long shopId,
                AISubscriptionQueryParameters query)
        {
            await EnsureShopOwnershipAsync(userId, shopId);

            var now = DateTime.UtcNow;

            var subscriptions =
                GetOwnedSubscriptionsQuery(userId, shopId);

            subscriptions =
                AISubscriptionQueryHelper.ApplyFilters(
                    subscriptions,
                    query,
                    now);

            return await AISubscriptionQueryHelper.ToPagedResultAsync(
                subscriptions,
                query,
                AISubscriptionQueryHelper.CreateProjection(now));
        }

        // GET SUBSCRIPTION BY ID
        public async Task<AISubscriptionResponse>
            GetSubscriptionByIdAsync(
                string userId,
                long shopId,
                long id)
        {
            var now = DateTime.UtcNow;

            var subscription =
                await GetOwnedSubscriptionsQuery(userId, shopId)
                    .Where(s => s.Id == id)
                    .Select(
                        AISubscriptionQueryHelper.CreateProjection(now))
                    .FirstOrDefaultAsync();

            if (subscription == null)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            return subscription;
        }

        // CANCEL SUBSCRIPTION
        public async Task CancelSubscriptionAsync(
            string userId,
            long shopId,
            long id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await LockShopAsync(userId, shopId);

            var subscription =
                await _context.ShopAISubscriptions
                    .Include(s => s.Payment)
                    .FirstOrDefaultAsync(s =>
                        s.Id == id &&
                        s.ShopId == shopId);

            if (subscription == null)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            if (subscription.Status !=
                ShopAISubscriptionStatus.PendingPayment)
            {
                throw new BadRequestException(
                    "Only pending subscriptions can be cancelled.");
            }

            if (subscription.Payment == null ||
                subscription.Payment.Status !=
                    AIPackagePaymentStatus.Pending)
            {
                throw new ConflictException(
                    "Invalid subscription payment status.");
            }

            var paymentTransactions = await _context.PaymentTransactions
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "PaymentTransactions"
                    WHERE "AIPackagePaymentId" = {subscription.Payment.Id}
                    ORDER BY "Id" DESC
                    LIMIT 1
                    FOR UPDATE
                    """)
                .ToListAsync();

            var paymentTransaction =
                paymentTransactions.SingleOrDefault();

            if (paymentTransaction != null)
            {
                if (paymentTransaction.Status !=
                    PaymentTransactionStatus.Pending)
                {
                    throw new ConflictException(
                        "Payment transaction cannot be cancelled.");
                }

                var paymentLink = await _payOSService
                    .GetPaymentLinkAsync(paymentTransaction.OrderCode);

                if (paymentLink.OrderCode !=
                        paymentTransaction.OrderCode ||
                    paymentLink.Amount != paymentTransaction.Amount ||
                    paymentLink.AmountPaid != 0 ||
                    paymentLink.AmountRemaining != paymentTransaction.Amount ||
                    (paymentTransaction.PaymentLinkId != null &&
                     paymentTransaction.PaymentLinkId != paymentLink.Id) ||
                    !string.Equals(
                        paymentLink.Status.ToString(),
                        "CANCELLED",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(
                        "PayOS payment has not been cancelled.");
                }

                paymentTransaction.Status =
                    PaymentTransactionStatus.Cancelled;

                paymentTransaction.PaymentLinkId = paymentLink.Id;
                paymentTransaction.UpdatedAt = DateTime.UtcNow;
            }

            subscription.Status =
                ShopAISubscriptionStatus.Cancelled;

            subscription.Payment.Status =
                AIPackagePaymentStatus.Cancelled;

            subscription.Payment.Note =
                "Cancelled by seller.";

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        // PRIVATE METHODS

        private IQueryable<ShopAISubscription>
            GetOwnedSubscriptionsQuery(
                string userId,
                long shopId)
        {
            return _context.ShopAISubscriptions
                .AsNoTracking()
                .Where(s =>
                    s.ShopId == shopId &&
                    s.Shop!.OwnerId == userId);
        }

        private async Task EnsureShopOwnershipAsync(
            string userId,
            long shopId)
        {
            var exists = await _context.Shops
                .AsNoTracking()
                .AnyAsync(s =>
                    s.Id == shopId &&
                    s.OwnerId == userId);

            if (!exists)
            {
                throw new NotFoundException("Shop not found.");
            }
        }

        private async Task<Shop> LockShopAsync(
            string userId,
            long shopId)
        {
            var shops = await _context.Shops
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM "Shops"
                    WHERE "Id" = {shopId}
                      AND "OwnerId" = {userId}
                    FOR UPDATE
                    """)
                .ToListAsync();

            var shop = shops.SingleOrDefault();

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }

        private async Task<AIPackage> LockPackageAsync(
            long packageId)
        {
            var packages = await _context.AIPackages
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM "AIPackages"
                    WHERE "Id" = {packageId}
                    FOR SHARE
                    """)
                .AsNoTracking()
                .ToListAsync();

            var package = packages.SingleOrDefault();

            if (package == null)
            {
                throw new NotFoundException(
                    "AI package not found.");
            }

            return package;
        }

        private async Task SynchronizeSubscriptionStatusAsync(
            long shopId,
            DateTime now)
        {
            // Active -> Expired
            await _context.ShopAISubscriptions
                .Where(s =>
                    s.ShopId == shopId &&
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate <= now)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        s => s.Status,
                        ShopAISubscriptionStatus.Expired));

            // Active -> Exhausted
            await _context.ShopAISubscriptions
                .Where(s =>
                    s.ShopId == shopId &&
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate > now &&
                    s.Usage != null &&
                    s.Usage.UsedCount >= s.TotalCredits)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        s => s.Status,
                        ShopAISubscriptionStatus.Exhausted));
        }

        public async Task<AISubscriptionResponse> CreatePaymentLinkAsync(
            string userId,
            long shopId,
            long id)
        {
            if (!_configuration.GetValue<bool>(
                    "PayOS:EnableAISubscription"))
            {
                throw new BadRequestException(
                    "Online AI package payment is currently unavailable.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var shop = await LockShopAsync(userId, shopId);

            if (shop.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can purchase AI packages.");
            }

            var subscription = await _context.ShopAISubscriptions
                .Include(s => s.Payment)
                .FirstOrDefaultAsync(s =>
                    s.Id == id && s.ShopId == shopId);

            if (subscription == null)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            var payment = subscription.Payment;

            if (subscription.Status !=
                    ShopAISubscriptionStatus.PendingPayment ||
                payment == null ||
                payment.Status != AIPackagePaymentStatus.Pending)
            {
                throw new ConflictException(
                    "Invalid subscription payment status.");
            }

            var transactions = await _context.PaymentTransactions
                .FromSqlInterpolated($"""
            SELECT *
            FROM "PaymentTransactions"
            WHERE "AIPackagePaymentId" = {payment.Id}
              AND "Status" = 'Pending'
            FOR UPDATE
            """)
                .ToListAsync();

            var paymentTransaction = transactions.SingleOrDefault();

            if (paymentTransaction == null)
            {
                throw new ConflictException(
                    "No pending PayOS transaction found.");
            }

            if (paymentTransaction.Amount != subscription.Price ||
                paymentTransaction.Amount != payment.Amount ||
                paymentTransaction.Amount <= 0 ||
                paymentTransaction.Amount > int.MaxValue ||
                decimal.Truncate(paymentTransaction.Amount) !=
                    paymentTransaction.Amount)
            {
                throw new ConflictException(
                    "Invalid payment transaction amount.");
            }

            // Sử dụng lại link thanh toán hiện có
            if (!string.IsNullOrWhiteSpace(
                    paymentTransaction.PaymentLinkId) &&
                !string.IsNullOrWhiteSpace(
                    paymentTransaction.CheckoutUrl))
            {
                await transaction.CommitAsync();

                return await GetSubscriptionByIdAsync(
                    userId, shopId, id);
            }

            var returnUrl = _configuration["PayOS:AIReturnUrl"];
            var cancelUrl = _configuration["PayOS:AICancelUrl"];

            if (string.IsNullOrWhiteSpace(returnUrl) ||
                string.IsNullOrWhiteSpace(cancelUrl))
            {
                throw new InvalidOperationException(
                    "AI payment redirect URLs are missing.");
            }

            var result = await _payOSService.CreatePaymentLinkAsync(
                paymentTransaction.OrderCode,
                (int)paymentTransaction.Amount,
                "FASHION AI PACKAGE",
                $"{returnUrl.TrimEnd('/')}/{shopId}/{id}",
                $"{cancelUrl.TrimEnd('/')}/{shopId}/{id}");

            paymentTransaction.PaymentLinkId = result.PaymentLinkId;
            paymentTransaction.CheckoutUrl = result.CheckoutUrl;
            paymentTransaction.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return await GetSubscriptionByIdAsync(
                userId, shopId, id);
        }
    }
}