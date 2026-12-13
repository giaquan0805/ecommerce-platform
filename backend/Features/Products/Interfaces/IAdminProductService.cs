using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Products.DTOs.Admin;

namespace ecommerce_platform.Features.Products.Interfaces
{
    public interface IAdminProductService
    {
        Task<PagedResult<AdminProductListResponse>> GetProductsAsync(
            AdminProductQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<AdminProductDetailResponse> GetProductByIdAsync(
            long productId,
            CancellationToken cancellationToken = default);

        Task BlockProductAsync(
            long productId,
            BlockProductRequest request,
            CancellationToken cancellationToken = default);

        Task UnblockProductAsync(
            long productId,
            CancellationToken cancellationToken = default);
    }
}