using ecommerce_platform.Features.Products.DTOs.Seller;

namespace ecommerce_platform.Features.Products.Interfaces
{
    public interface ISellerProductImageService
    {
        Task<SellerProductImageResponse> UploadImageAsync(
            string userId,
            long shopId,
            long productId,
            UploadProductImageRequest request,
            CancellationToken cancellationToken = default);

        Task<List<SellerProductImageResponse>> GetImagesAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default);

        Task<SellerProductImageResponse> GetImageByIdAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            CancellationToken cancellationToken = default);

        Task<SellerProductImageResponse> UpdateImageAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            UpdateProductImageRequest request,
            CancellationToken cancellationToken = default);

        Task SetPrimaryImageAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            CancellationToken cancellationToken = default);

        Task DeleteImageAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            CancellationToken cancellationToken = default);
    }
}