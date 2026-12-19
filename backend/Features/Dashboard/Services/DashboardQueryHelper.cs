using System.Globalization;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Dashboard.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Dashboard.Services
{
    internal static class DashboardQueryHelper
    {
        public static async Task<List<MonthlySalesResponse>>
            GetMonthlySalesAsync(IQueryable<Payment> paidPayments)
        {
            var offset = TimeSpan.FromHours(7);
            var now = DateTimeOffset.UtcNow.ToOffset(offset);

            var currentMonth = new DateTimeOffset(
                now.Year,
                now.Month,
                1,
                0,
                0,
                0,
                offset);

            var results = new List<MonthlySalesResponse>();

            for (var i = 5; i >= 0; i--)
            {
                var month = currentMonth.AddMonths(-i);

                var startDate = month.UtcDateTime;
                var endDate = month.AddMonths(1).UtcDateTime;

                var amount = await paidPayments
                    .Where(p =>
                        p.PaidAt >= startDate &&
                        p.PaidAt < endDate)
                    .SumAsync(p => (decimal?)p.Amount) ?? 0m;

                results.Add(new MonthlySalesResponse
                {
                    Month = month.ToString(
                        "yyyy-MM",
                        CultureInfo.InvariantCulture),

                    Amount = amount
                });
            }

            return results;
        }

        public static async Task<List<OrderStatusCountResponse>>
            GetOrderStatusesAsync(IQueryable<Order> orders)
        {
            var counts = await orders
                .GroupBy(o => o.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    x => x.Status,
                    x => x.Count);

            return Enum.GetValues<OrderStatus>()
                .Select(status => new OrderStatusCountResponse
                {
                    Status = status.ToString(),

                    Count = counts.GetValueOrDefault(status)
                })
                .ToList();
        }
    }
}