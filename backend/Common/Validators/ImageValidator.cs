using ecommerce_platform.Common.Exceptions;

namespace ecommerce_platform.Common.Validators
{
    public static class ImageValidator
    {
        private const long DefaultMaxFileSize = 5 * 1024 * 1024;

        private static readonly Dictionary<string, string> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                { ".jpg", "image/jpeg" },
                { ".jpeg", "image/jpeg" },
                { ".png", "image/png" },
                { ".webp", "image/webp" }
            };

        public static async Task ValidateAsync(
            IFormFile? file,
            long maxFileSize = DefaultMaxFileSize,
            CancellationToken cancellationToken = default)
        {
            // 1. Validate file
            if (file == null || file.Length == 0)
            {
                throw new BadRequestException("Image file is required.");
            }

            // 2. Validate file size
            if (file.Length > maxFileSize)
            {
                throw new BadRequestException($"Image size must not exceed {maxFileSize / 1024.0 / 1024.0:0.##} MB.");
            }

            // 3. Validate extension
            var extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.TryGetValue(extension, out var expectedMimeType))
            {
                throw new BadRequestException("Only JPEG, PNG and WebP images are allowed.");
            }

            // 4. Validate MIME type
            if (!string.Equals(
                file.ContentType,
                expectedMimeType,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException("Invalid image content type.");
            }

            // 5. Validate file signature
            await using var stream = file.OpenReadStream();

            var header = new byte[12];

            var bytesRead = await stream.ReadAtLeastAsync(
                header.AsMemory(),
                header.Length,
                false,
                cancellationToken: cancellationToken);

            if (bytesRead < header.Length || !HasValidSignature(header, expectedMimeType))
            {
                throw new BadRequestException("Invalid image file.");
            }
        }

        private static bool HasValidSignature(byte[] header, string mimeType)
        {
            return mimeType switch
            {
                "image/jpeg" =>
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                "image/png" =>
                    header.AsSpan(0, 8).SequenceEqual(
                        new byte[]
                        {
                            0x89, 0x50, 0x4E, 0x47,
                            0x0D, 0x0A, 0x1A, 0x0A
                        }),

                "image/webp" =>
                    header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                    header.AsSpan(8, 4).SequenceEqual("WEBP"u8),

                _ => false
            };
        }
    }
}