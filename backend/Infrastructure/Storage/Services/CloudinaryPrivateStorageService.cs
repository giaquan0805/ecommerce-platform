using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using ecommerce_platform.Infrastructure.Storage.Interfaces;

using ImageUploadResult = ecommerce_platform.Infrastructure.Storage.Models.ImageUploadResult;

namespace ecommerce_platform.Infrastructure.Storage.Services
{
    public class CloudinaryPrivateStorageService : IPrivateImageStorageService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryPrivateStorageService(Cloudinary cloudinary)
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
                Overwrite = false,
                Type = "authenticated"
            };

            var result = await _cloudinary.UploadAsync(
                uploadParams,
                cancellationToken);

            if (result.Error != null ||
                result.SecureUrl == null ||
                string.IsNullOrWhiteSpace(result.PublicId))
            {
                throw new InvalidOperationException(
                    "Failed to upload private image.");
            }

            return new ImageUploadResult
            {
                PublicId = result.PublicId,
                Url = result.SecureUrl.ToString()
            };
        }

        public string GetSignedUrl(string publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                throw new ArgumentException(
                    "PublicId is required.",
                    nameof(publicId));
            }

            return _cloudinary.Api.UrlImgUp
                .Type("authenticated")
                .Signed(true)
                .BuildUrl(publicId);
        }

        public async Task DeleteAsync(
            string publicId,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var deleteParams = new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Type = "authenticated",
                Invalidate = true
            };

            var result = await _cloudinary.DestroyAsync(deleteParams);

            if (result.Error != null ||
                (result.Result != "ok" &&
                 result.Result != "not found"))
            {
                throw new InvalidOperationException("Failed to delete private image.");
            }
        }
    }
}