using ecommerce_platform.Features.Shops.DTOs;

namespace ecommerce_platform.Features.Shops.Interfaces
{
    public interface IShopService
    {
        Task<List<ShopListResponse>> GetShopsAsync();

        Task<ShopDetailResponse> GetShopByIdAsync(long id);
    }
}