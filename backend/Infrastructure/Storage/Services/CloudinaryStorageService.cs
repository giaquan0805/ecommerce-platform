using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using ImageUploadResult = ecommerce_platform.Infrastructure.Storage.Models.ImageUploadResult;

namespace ecommerce_platform.Infrastructure.Storage.Services
{
    public class CloudinaryStorageService : IImageStorageService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryStorageService(Cloudinary cloudinary)
        {
            _cloudinary = cloudinary;
        }

        public async Task<ImageUploadResult> UploadAsync(
            Stream stream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, stream),
                Folder = folder,
                PublicId = Guid.NewGuid().ToString("N"),
                Overwrite = false
            };

            var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);

            if (result.Error != null ||
                result.SecureUrl == null ||
                string.IsNullOrWhiteSpace(result.PublicId))
            {
                throw new InvalidOperationException($"Image upload failed: {result.Error?.Message}");
            }

            return new ImageUploadResult
            {
                PublicId = result.PublicId,
                Url = result.SecureUrl.ToString()
            };
        }

        public async Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Invalidate = true
            };

            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Error != null ||
                (result.Result != "ok" &&
                 result.Result != "not found"))
            {
                throw new InvalidOperationException($"Image deletion failed: {result.Error?.Message}");
            }
        }
    }
}