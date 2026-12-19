using ecommerce_platform.Features.Dashboard.DTOs;

namespace ecommerce_platform.Features.Dashboard.Interfaces
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardResponse> GetDashboardAsync();
    }
}