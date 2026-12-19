using ecommerce_platform.Data;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Dashboard.DTOs;
using ecommerce_platform.Features.Dashboard.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Dashboard.Services
{
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly AppDbContext _context;

        public AdminDashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardResponse> GetDashboardAsync()
        {
            var paidPayments = _context.Payments
                .AsNoTracking()
                .Where(p => p.Status == PaymentStatus.Paid);

            var orders = _context.Orders
                .AsNoTracking();

            var orderStatuses = await DashboardQueryHelper
                .GetOrderStatusesAsync(orders);

            return new AdminDashboardResponse
            {
                TotalUsers = await _context.Users
                    .CountAsync(),

                TotalShops = await _context.Shops
                    .CountAsync(),

                ActiveShops = await _context.Shops
                    .CountAsync(s =>
                        s.Status == ShopStatus.Active),

                PendingShops = await _context.Shops
                    .CountAsync(s =>
                        s.Status == ShopStatus.Pending),

                TotalProducts = await _context.Products
                    .CountAsync(),

                TotalOrders = orderStatuses.Sum(o => o.Count),

                TotalPaidOrderAmount = await paidPayments
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m,

                TotalAIPackageRevenue = await _context.AIPackagePayments
                    .Where(p =>
                        p.Status == AIPackagePaymentStatus.Paid)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m,

                TotalTryOnRequests = await _context.TryOnRequests
                    .CountAsync(),

                SuccessfulTryOnRequests = await _context.TryOnRequests
                    .CountAsync(t =>
                        t.Status == TryOnRequestStatus.Succeeded),

                MonthlySales = await DashboardQueryHelper
                    .GetMonthlySalesAsync(paidPayments),

                OrderStatuses = orderStatuses
            };
        }
    }
}