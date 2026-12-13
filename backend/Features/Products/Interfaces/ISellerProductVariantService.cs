using ecommerce_platform.Features.Products.DTOs.Seller;

namespace ecommerce_platform.Features.Products.Interfaces
{
    public interface ISellerProductVariantService
    {
        Task<SellerProductVariantResponse> CreateVariantAsync(
            string userId,
            long shopId,
            long productId,
            CreateProductVariantRequest request,
            CancellationToken cancellationToken = default);

        Task<List<SellerProductVariantResponse>> GetVariantsAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task<SellerProductVariantResponse> GetVariantByIdAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
            CancellationToken cancellationToken = default);

        Task<SellerProductVariantResponse> UpdateVariantAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
            UpdateProductVariantRequest request,
            CancellationToken cancellationToken = default);

        Task<SellerProductVariantResponse> UpdateStockAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
            UpdateVariantStockRequest request,
            CancellationToken cancellationToken = default);

        Task ActivateVariantAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
            CancellationToken cancellationToken = default);

        Task DeactivateVariantAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
            CancellationToken cancellationToken = default);
    }
}