using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Dashboard.DTOs;
using ecommerce_platform.Features.Dashboard.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Dashboard.Services
{
    public class SellerDashboardService : ISellerDashboardService
    {
        private readonly AppDbContext _context;

        public SellerDashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SellerDashboardResponse> GetDashboardAsync(
            string userId,
            long shopId)
        {
            // 1. Validate shop ownership
            var shop = await _context.Shops
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == shopId &&
                    s.OwnerId == userId);

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            // 2. Prepare queries
            var products = _context.Products
                .AsNoTracking()
                .Where(p => p.ShopId == shopId);

            var orders = _context.Orders
                .AsNoTracking()
                .Where(o => o.ShopId == shopId);

            var paidPayments = _context.Payments
                .AsNoTracking()
                .Where(p =>
                    p.Order!.ShopId == shopId &&
                    p.Status == PaymentStatus.Paid);

            var orderStatuses = await DashboardQueryHelper
                .GetOrderStatusesAsync(orders);

            // 3. Return dashboard
            return new SellerDashboardResponse
            {
                ShopId = shop.Id,
                ShopName = shop.Name,

                TotalProducts = await products.CountAsync(),

                ActiveProducts = await products.CountAsync(p =>
                    p.Status == ProductStatus.Active &&
                    !p.IsBlockedByAdmin),

                TotalOrders = orderStatuses.Sum(o => o.Count),

                PendingOrders = orderStatuses
                    .First(o =>
                        o.Status == OrderStatus.Pending.ToString())
                    .Count,

                CompletedOrders = orderStatuses
                    .First(o =>
                        o.Status == OrderStatus.Completed.ToString())
                    .Count,

                TotalPaidOrderAmount = await paidPayments
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m,

                TotalTryOnRequests = await _context.TryOnRequests
                    .CountAsync(t => t.ShopId == shopId),

                AIUsage = await GetAIUsageAsync(shopId),

                MonthlySales = await DashboardQueryHelper
                    .GetMonthlySalesAsync(paidPayments),

                OrderStatuses = orderStatuses
            };
        }

        private async Task<AIUsageSummaryResponse?> GetAIUsageAsync(
            long shopId)
        {
            var now = DateTime.UtcNow;

            var usage = await _context.ShopAISubscriptions
                .AsNoTracking()
                .Where(s =>
                    s.ShopId == shopId &&
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.StartDate <= now &&
                    s.EndDate > now &&
                    s.Payment != null &&
                    s.Payment.Status == AIPackagePaymentStatus.Paid &&
                    s.Usage != null)
                .Select(s => new AIUsageSummaryResponse
                {
                    SubscriptionId = s.Id,
                    PackageName = s.PackageName,
                    TotalCredits = s.TotalCredits,
                    UsedCredits = s.Usage!.UsedCount,
                    ReservedCredits = s.Usage.ReservedCount,
                    EndDate = s.EndDate
                })
                .FirstOrDefaultAsync();

            if (usage != null)
            {
                usage.RemainingCredits = (int)Math.Max(
                    0L,
                    (long)usage.TotalCredits -
                    usage.UsedCredits -
                    usage.ReservedCredits);
            }

            return usage;
        }
    }
}