using ecommerce_platform.Features.Dashboard.DTOs;

namespace ecommerce_platform.Features.Dashboard.Interfaces
{
    public interface ISellerDashboardService
    {
        Task<SellerDashboardResponse> GetDashboardAsync(
            string userId,
            long shopId);
    }
}