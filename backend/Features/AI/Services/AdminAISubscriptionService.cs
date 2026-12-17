using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.AI.Services
{
    public class AdminAISubscriptionService
        : IAdminAISubscriptionService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminAISubscriptionService> _logger;

        public AdminAISubscriptionService(
            AppDbContext context,
            IConfiguration configuration,
            ILogger<AdminAISubscriptionService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        // GET ALL SUBSCRIPTIONS
        public async Task<PagedResult<AdminAISubscriptionResponse>>
            GetSubscriptionsAsync(
                AdminAISubscriptionQueryParameters query)
        {
            if (query.ShopId.HasValue &&
                query.ShopId.Value <= 0)
            {
                throw new BadRequestException(
                    "Invalid shop ID.");
            }

            var now = DateTime.UtcNow;

            var subscriptions = _context.ShopAISubscriptions
                .AsNoTracking()
                .AsQueryable();

            if (query.ShopId.HasValue)
            {
                subscriptions = subscriptions.Where(s =>
                    s.ShopId == query.ShopId.Value);
            }

            subscriptions =
                AISubscriptionQueryHelper.ApplyFilters(
                    subscriptions,
                    query,
                    now);

            return await AISubscriptionQueryHelper.ToPagedResultAsync(
                subscriptions,
                query,
                AISubscriptionQueryHelper.CreateAdminProjection(now));
        }

        // GET SUBSCRIPTION BY ID
        public async Task<AdminAISubscriptionResponse>
            GetSubscriptionByIdAsync(long id)
        {
            var now = DateTime.UtcNow;

            var subscription = await _context.ShopAISubscriptions
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(
                    AISubscriptionQueryHelper.CreateAdminProjection(now))
                .FirstOrDefaultAsync();

            if (subscription == null)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            return subscription;
        }

        // CONFIRM SIMULATED PAYMENT
        public async Task ConfirmPaymentAsync(
            string adminId,
            long id)
        {
            EnsureSimulatedPaymentEnabled();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var shop = await LockShopBySubscriptionAsync(id);

            var subscription =
                await GetSubscriptionForUpdateAsync(id, shop.Id);

            ValidatePendingSubscription(subscription);

            if (shop.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can activate AI subscriptions.");
            }

            var payment = subscription.Payment!;

            await EnsureNoExternalPaymentAsync(payment);

            if (subscription.Usage != null)
            {
                throw new ConflictException(
                    "AI usage has already been initialized.");
            }

            if (subscription.Price <= 0 ||
                subscription.TotalCredits <= 0 ||
                subscription.DurationDays < 1 ||
                subscription.DurationDays > 365 ||
                payment.Amount != subscription.Price)
            {
                throw new ConflictException(
                    "Invalid subscription configuration.");
            }

            var now = DateTime.UtcNow;

            // UPDATE PAYMENT
            payment.Status = AIPackagePaymentStatus.Paid;

            payment.TransactionReference =
                $"SIM-AI-{Guid.NewGuid():N}";

            payment.ConfirmedByUserId = adminId;

            payment.PaidAt = now;

            payment.Note =
                "Simulated payment confirmed by administrator. " +
                "No actual money was transferred.";

            // ACTIVATE SUBSCRIPTION
            subscription.Status =
                ShopAISubscriptionStatus.Active;

            subscription.StartDate = now;

            subscription.EndDate =
                now.AddDays(subscription.DurationDays);

            // INITIALIZE AI USAGE
            subscription.Usage = new ShopAIUsage
            {
                ShopAISubscriptionId = subscription.Id,
                UsedCount = 0,
                ReservedCount = 0,
                CreatedAt = now
            };

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation(
                "Admin {AdminId} confirmed simulated payment " +
                "for AI subscription {SubscriptionId} of shop {ShopId}.",
                adminId,
                subscription.Id,
                shop.Id);
        }

        // REJECT SIMULATED PAYMENT
        public async Task RejectPaymentAsync(
            string adminId,
            long id,
            RejectAIPackagePaymentRequest request)
        {
            EnsureSimulatedPaymentEnabled();

            if (string.IsNullOrWhiteSpace(request.Reason) ||
                request.Reason.Length > 1000)
            {
                throw new BadRequestException(
                    "Rejection reason is required and " +
                    "must not exceed 1000 characters.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var shop = await LockShopBySubscriptionAsync(id);

            var subscription =
                await GetSubscriptionForUpdateAsync(id, shop.Id);

            ValidatePendingSubscription(subscription);

            var payment = subscription.Payment!;

            await EnsureNoExternalPaymentAsync(payment);

            subscription.Status =
                ShopAISubscriptionStatus.Cancelled;

            payment.Status =
                AIPackagePaymentStatus.Rejected;

            payment.Note = request.Reason.Trim();

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation(
                "Admin {AdminId} rejected payment " +
                "for AI subscription {SubscriptionId} of shop {ShopId}.",
                adminId,
                subscription.Id,
                shop.Id);
        }

        // PRIVATE METHODS

        private void EnsureSimulatedPaymentEnabled()
        {
            var isEnabled = _configuration.GetValue<bool>(
                "AIPayment:EnableSimulatedPayment");

            if (!isEnabled)
            {
                throw new ForbiddenException(
                    "Simulated AI payments are disabled.");
            }
        }

        private async Task<Shop> LockShopBySubscriptionAsync(
            long subscriptionId)
        {
            var shopId = await _context.ShopAISubscriptions
                .AsNoTracking()
                .Where(s => s.Id == subscriptionId)
                .Select(s => (long?)s.ShopId)
                .FirstOrDefaultAsync();

            if (!shopId.HasValue)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            var shops = await _context.Shops
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM "Shops"
                    WHERE "Id" = {shopId.Value}
                    FOR UPDATE
                    """)
                .ToListAsync();

            var shop = shops.SingleOrDefault();

            if (shop == null)
            {
                throw new NotFoundException(
                    "Shop not found.");
            }

            return shop;
        }

        private async Task<ShopAISubscription>
            GetSubscriptionForUpdateAsync(
                long id,
                long shopId)
        {
            var subscription =
                await _context.ShopAISubscriptions
                    .Include(s => s.Payment)
                    .Include(s => s.Usage)
                    .FirstOrDefaultAsync(s =>
                        s.Id == id &&
                        s.ShopId == shopId);

            if (subscription == null)
            {
                throw new NotFoundException(
                    "AI subscription not found.");
            }

            return subscription;
        }

        private static void ValidatePendingSubscription(
            ShopAISubscription subscription)
        {
            if (subscription.Status !=
                ShopAISubscriptionStatus.PendingPayment)
            {
                throw new BadRequestException(
                    "Only pending subscriptions can be processed.");
            }

            if (subscription.Payment == null ||
                subscription.Payment.Status !=
                    AIPackagePaymentStatus.Pending)
            {
                throw new ConflictException(
                    "Invalid subscription payment status.");
            }
        }

        private async Task EnsureNoExternalPaymentAsync(
            AIPackagePayment payment)
        {
            var hasExternalPayment =
                await _context.Entry(payment)
                    .Collection(p => p.PaymentTransactions)
                    .Query()
                    .AnyAsync();

            if (hasExternalPayment)
            {
                throw new ConflictException(
                    "Subscriptions with external payment transactions " +
                    "cannot be processed through simulated payment.");
            }
        }
    }
}