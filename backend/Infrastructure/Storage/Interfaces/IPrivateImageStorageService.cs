using ecommerce_platform.Infrastructure.Storage.Models;

namespace ecommerce_platform.Infrastructure.Storage.Interfaces
{
    public interface IPrivateImageStorageService
    {
        Task<ImageUploadResult> UploadAsync(
            Stream stream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);

        string GetSignedUrl(string publicId);

        Task DeleteAsync(
            string publicId,
            CancellationToken cancellationToken = default);
    }
}