using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Validators;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Products.Services
{
    public class SellerProductImageService
        : ISellerProductImageService
    {
        private readonly AppDbContext _context;
        private readonly IImageStorageService _imageStorageService;
        private readonly ILogger<SellerProductImageService> _logger;

        public SellerProductImageService(
            AppDbContext context,
            IImageStorageService imageStorageService,
            ILogger<SellerProductImageService> logger)
        {
            _context = context;
            _imageStorageService = imageStorageService;
            _logger = logger;
        }

        // ==================== UPLOAD ====================

        public async Task<SellerProductImageResponse> UploadImageAsync(
            string userId,
            long shopId,
            long productId,
            UploadProductImageRequest request,
            CancellationToken cancellationToken = default)
        {
            await EnsureProductOwnershipAsync(
                userId,
                shopId,
                productId,
                cancellationToken,
                requireEditable: true);

            await ImageValidator.ValidateAsync(
                request.File,
                5 * 1024 * 1024,
                cancellationToken);

            if (!request.ImageType.HasValue ||
                !Enum.IsDefined(request.ImageType.Value))
            {
                throw new BadRequestException(
                    "Invalid image type.");
            }

            var imageType = request.ImageType.Value;

            var color = string.IsNullOrWhiteSpace(request.Color)
                ? null
                : request.Color.Trim().ToUpperInvariant();

            ValidateImageMetadata(
                imageType,
                color,
                request.IsPrimary);

            await EnsureImageTypeAvailableAsync(
                productId,
                imageType,
                color,
                cancellationToken);

            var folder =
                $"ecommerce-platform/shops/{shopId}/products/{productId}";

            await using var stream = request.File.OpenReadStream();

            var uploadResult = await _imageStorageService.UploadAsync(
                stream,
                Path.GetFileName(request.File.FileName),
                folder,
                cancellationToken);

            var commitStarted = false;

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        cancellationToken);

                var product = await GetEditableProductAsync(
                    userId,
                    shopId,
                    productId,
                    cancellationToken);

                await EnsureImageTypeAvailableAsync(
                    productId,
                    imageType,
                    color,
                    cancellationToken);

                var isPrimary = false;

                if (imageType == ProductImageType.Gallery)
                {
                    var hasPrimaryImage =
                        await _context.ProductImages.AnyAsync(i =>
                            i.ProductId == productId &&
                            i.IsPrimary,
                            cancellationToken);

                    isPrimary =
                        request.IsPrimary || !hasPrimaryImage;
                }

                if (isPrimary)
                {
                    await ClearPrimaryImageAsync(
                        productId,
                        cancellationToken);
                }

                var image = new ProductImage
                {
                    ProductId = productId,
                    Color = color,
                    ImageUrl = uploadResult.Url,
                    PublicId = uploadResult.PublicId,
                    ImageType = imageType,
                    IsPrimary = isPrimary,
                    SortOrder = request.SortOrder,
                    AltText = NormalizeOptionalText(request.AltText)
                };

                _context.ProductImages.Add(image);

                product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                commitStarted = true;

                await transaction.CommitAsync(cancellationToken);

                return MapToResponse(image);
            }
            catch
            {
                if (!commitStarted)
                {
                    await TryDeleteCloudinaryImageAsync(
                        uploadResult.PublicId);
                }
                else
                {
                    _logger.LogWarning(
                        "Database commit outcome is uncertain. " +
                        "Retaining Cloudinary image {PublicId}.",
                        uploadResult.PublicId);
                }

                throw;
            }
        }

        // ==================== READ ====================

        public async Task<List<SellerProductImageResponse>>
            GetImagesAsync(
                string userId,
                long shopId,
                long productId,
                CancellationToken cancellationToken = default)
        {
            await EnsureProductOwnershipAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            return await _context.ProductImages
                .AsNoTracking()
                .Where(i => i.ProductId == productId)
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .Select(ImageProjection)
                .ToListAsync(cancellationToken);
        }

        public async Task<SellerProductImageResponse>
            GetImageByIdAsync(
                string userId,
                long shopId,
                long productId,
                long imageId,
                CancellationToken cancellationToken = default)
        {
            await EnsureProductOwnershipAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            var image = await _context.ProductImages
                .AsNoTracking()
                .Where(i =>
                    i.Id == imageId &&
                    i.ProductId == productId)
                .Select(ImageProjection)
                .FirstOrDefaultAsync(cancellationToken);

            return image ?? throw new NotFoundException(
                "Product image not found.");
        }

        // ==================== UPDATE ====================

        public async Task<SellerProductImageResponse>
            UpdateImageAsync(
                string userId,
                long shopId,
                long productId,
                long imageId,
                UpdateProductImageRequest request,
                CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetEditableProductAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            var image = await GetImageForUpdateAsync(
                productId,
                imageId,
                cancellationToken);

            if (!request.SortOrder.HasValue ||
                request.SortOrder.Value < 0)
            {
                throw new BadRequestException(
                    "Invalid sort order.");
            }

            image.SortOrder = request.SortOrder.Value;
            image.AltText = NormalizeOptionalText(request.AltText);

            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(image);
        }

        // ==================== SET PRIMARY ====================

        public async Task SetPrimaryImageAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetEditableProductAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            var image = await GetImageForUpdateAsync(
                productId,
                imageId,
                cancellationToken);

            if (image.ImageType != ProductImageType.Gallery)
            {
                throw new BadRequestException(
                    "Only gallery images can be primary images.");
            }

            if (image.IsPrimary)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            await ClearPrimaryImageAsync(
                productId,
                cancellationToken);

            image.IsPrimary = true;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // ==================== DELETE ====================

        public async Task DeleteImageAsync(
            string userId,
            long shopId,
            long productId,
            long imageId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetEditableProductAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            var image = await GetImageForUpdateAsync(
                productId,
                imageId,
                cancellationToken);

            if (product.Status == ProductStatus.Active &&
                image.IsPrimary)
            {
                throw new BadRequestException(
                    "Set another primary image before deleting " +
                    "the primary image of an active product.");
            }

            if (product.IsTryOnEnabled &&
                image.ImageType == ProductImageType.TryOnFront &&
                image.Color != null)
            {
                var color = image.Color.ToUpperInvariant();

                var hasActiveVariant =
                    await _context.ProductVariants.AnyAsync(v =>
                        v.ProductId == productId &&
                        v.Status == ProductVariantStatus.Active &&
                        v.Color.ToUpper() == color,
                        cancellationToken);

                if (hasActiveVariant)
                {
                    throw new BadRequestException(
                        "Cannot delete a TryOnFront image required " +
                        "by an active variant.");
                }
            }

            var isUsedByTryOn =
                await _context.TryOnRequests.AnyAsync(r =>
                    r.ProductImageId == imageId,
                    cancellationToken);

            if (isUsedByTryOn)
            {
                throw new ConflictException(
                    "This image is referenced by try-on history " +
                    "and cannot be deleted.");
            }

            _context.ProductImages.Remove(image);

            product.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is Npgsql.PostgresException pg &&
                pg.SqlState ==
                    Npgsql.PostgresErrorCodes.ForeignKeyViolation)
            {
                throw new ConflictException(
                    "This image is referenced by existing data.");
            }

            await transaction.CommitAsync(cancellationToken);

            // Retain the Cloudinary file to protect historical
            // image URLs and order snapshots.

            _logger.LogInformation(
                "Product image {ImageId} removed from catalog. " +
                "Cloudinary asset {PublicId} retained.",
                imageId,
                image.PublicId);
        }

        // ==================== OWNERSHIP ====================

        private async Task EnsureProductOwnershipAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken,
            bool requireEditable = false)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Where(p =>
                    p.Id == productId &&
                    p.ShopId == shopId &&
                    p.Shop!.OwnerId == userId)
                .Select(p => new
                {
                    ProductStatus = p.Status,
                    ShopStatus = p.Shop!.Status
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (product == null)
            {
                throw new NotFoundException(
                    "Product not found.");
            }

            if (!requireEditable)
            {
                return;
            }

            if (product.ShopStatus != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can manage product images.");
            }

            if (product.ProductStatus == ProductStatus.Archived)
            {
                throw new BadRequestException(
                    "Archived products cannot be modified.");
            }
        }

        private async Task<Product> GetEditableProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken)
        {
            var shops = await _context.Shops
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Shops"
                    WHERE "Id" = {shopId}
                    AND "OwnerId" = {userId}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var shop = shops.SingleOrDefault()
                ?? throw new NotFoundException(
                    "Shop not found.");

            if (shop.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can manage product images.");
            }

            var products = await _context.Products
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Products"
                    WHERE "Id" = {productId}
                    AND "ShopId" = {shopId}
                    FOR UPDATE
                    """)
                .ToListAsync(cancellationToken);

            var product = products.SingleOrDefault()
                ?? throw new NotFoundException(
                    "Product not found.");

            if (product.Status == ProductStatus.Archived)
            {
                throw new BadRequestException(
                    "Archived products cannot be modified.");
            }

            return product;
        }

        private async Task<ProductImage> GetImageForUpdateAsync(
            long productId,
            long imageId,
            CancellationToken cancellationToken)
        {
            var images = await _context.ProductImages
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "ProductImages"
                    WHERE "Id" = {imageId}
                    AND "ProductId" = {productId}
                    FOR UPDATE
                    """)
                .ToListAsync(cancellationToken);

            return images.SingleOrDefault()
                ?? throw new NotFoundException(
                    "Product image not found.");
        }

        // ==================== VALIDATION ====================

        private static void ValidateImageMetadata(
            ProductImageType imageType,
            string? color,
            bool isPrimary)
        {
            if (isPrimary &&
                imageType != ProductImageType.Gallery)
            {
                throw new BadRequestException(
                    "Only gallery images can be primary images.");
            }

            if ((imageType == ProductImageType.TryOnFront ||
                 imageType == ProductImageType.TryOnBack) &&
                string.IsNullOrWhiteSpace(color))
            {
                throw new BadRequestException(
                    "Color is required for try-on images.");
            }

            if (imageType == ProductImageType.SizeChart &&
                color != null)
            {
                throw new BadRequestException(
                    "Size chart images cannot have a color.");
            }
        }

        private async Task EnsureImageTypeAvailableAsync(
            long productId,
            ProductImageType imageType,
            string? color,
            CancellationToken cancellationToken)
        {
            if (imageType == ProductImageType.Gallery)
            {
                return;
            }

            var images = _context.ProductImages
                .Where(i =>
                    i.ProductId == productId &&
                    i.ImageType == imageType);

            if (imageType == ProductImageType.TryOnFront ||
                imageType == ProductImageType.TryOnBack)
            {
                images = images.Where(i =>
                    i.Color != null &&
                    i.Color.ToUpper() == color);
            }

            if (await images.AnyAsync(cancellationToken))
            {
                throw new ConflictException(
                    "An image of this type already exists " +
                    "for the product or selected color.");
            }
        }

        // ==================== HELPERS ====================

        private async Task ClearPrimaryImageAsync(
            long productId,
            CancellationToken cancellationToken)
        {
            await _context.ProductImages
                .Where(i =>
                    i.ProductId == productId &&
                    i.IsPrimary)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(i => i.IsPrimary, false),
                    cancellationToken);
        }

        private async Task TryDeleteCloudinaryImageAsync(
            string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                return;
            }

            try
            {
                using var cleanupCts =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(15));

                await _imageStorageService.DeleteAsync(
                    publicId,
                    cleanupCts.Token);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to clean up Cloudinary image {PublicId}.",
                    publicId);
            }
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        // ==================== MAPPING ====================

        private static SellerProductImageResponse MapToResponse(
            ProductImage image)
        {
            return new SellerProductImageResponse
            {
                Id = image.Id,
                ProductId = image.ProductId,
                Color = image.Color,
                ImageUrl = image.ImageUrl,
                ImageType = image.ImageType.ToString(),
                IsPrimary = image.IsPrimary,
                SortOrder = image.SortOrder,
                AltText = image.AltText
            };
        }

        private static readonly
            Expression<Func<ProductImage, SellerProductImageResponse>>
            ImageProjection = i => new SellerProductImageResponse
            {
                Id = i.Id,
                ProductId = i.ProductId,
                Color = i.Color,
                ImageUrl = i.ImageUrl,
                ImageType = i.ImageType.ToString(),
                IsPrimary = i.IsPrimary,
                SortOrder = i.SortOrder,
                AltText = i.AltText
            };
    }
}