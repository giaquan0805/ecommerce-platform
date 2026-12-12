using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Shops.DTOs.Admin;

namespace ecommerce_platform.Features.Shops.Interfaces
{
    public interface IAdminShopService
    {
        Task<PagedResult<AdminShopResponse>> GetShopsAsync(
            AdminShopQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<AdminShopResponse> GetShopByIdAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task ApproveShopAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task RejectShopAsync(
            long id,
            RejectShopRequest request,
            CancellationToken cancellationToken = default);

        Task SuspendShopAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task RestoreShopAsync(
            long id,
            CancellationToken cancellationToken = default);
    }
}