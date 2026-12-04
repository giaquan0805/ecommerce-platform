using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Products.DTOs;

namespace ecommerce_platform.Features.Products.Interfaces
{
    public interface IProductService
    {
        Task<PagedResult<ProductListResponse>> GetProductsAsync(
            ProductQueryParameters query);

        Task<ProductDetailResponse> GetProductByIdAsync(long id);
    }
}