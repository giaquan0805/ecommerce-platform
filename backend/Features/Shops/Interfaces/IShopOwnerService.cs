using ecommerce_platform.Features.Shops.DTOs.Owner;
using Microsoft.AspNetCore.Http;

namespace ecommerce_platform.Features.Shops.Interfaces
{
    public interface IShopOwnerService
    {
        Task<ShopOwnerResponse> CreateShopAsync(
            string userId,
            CreateShopRequest request,
            CancellationToken cancellationToken = default);

        Task<List<ShopOwnerResponse>> GetMyShopsAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<ShopOwnerResponse> GetMyShopByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);

        Task<ShopOwnerResponse> UpdateShopAsync(
            string userId,
            long id,
            UpdateShopRequest request,
            CancellationToken cancellationToken = default);

        Task<ShopOwnerResponse> UpdateLogoAsync(
            string userId,
            long id,
            IFormFile file,
            CancellationToken cancellationToken = default);

        Task<ShopOwnerResponse> UpdateBannerAsync(
            string userId,
            long id,
            IFormFile file,
            CancellationToken cancellationToken = default);

        Task ResubmitShopAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);
    }
}