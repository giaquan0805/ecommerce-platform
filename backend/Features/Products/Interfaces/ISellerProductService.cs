using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Products.DTOs.Seller;

namespace ecommerce_platform.Features.Products.Interfaces
{
    public interface ISellerProductService
    {
        Task<SellerProductDetailResponse> CreateProductAsync(
            string userId,
            long shopId,
            CreateProductRequest request,
            CancellationToken cancellationToken = default);

        Task<PagedResult<SellerProductListResponse>> GetProductsAsync(
            string userId,
            long shopId,
            SellerProductQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<SellerProductDetailResponse> GetProductByIdAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task<SellerProductDetailResponse> UpdateProductAsync(
            string userId,
            long shopId,
            long productId,
            UpdateProductRequest request,
            CancellationToken cancellationToken = default);

        Task PublishProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task UnpublishProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task ArchiveProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task EnableTryOnAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task DisableTryOnAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);
    }
}