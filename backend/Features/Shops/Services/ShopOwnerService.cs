using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Validators;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Shops.DTOs.Owner;
using ecommerce_platform.Features.Shops.Interfaces;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ecommerce_platform.Features.Shops.Services
{
    public class ShopOwnerService : IShopOwnerService
    {
        private const long MaxLogoSize = 2 * 1024 * 1024;
        private const long MaxBannerSize = 5 * 1024 * 1024;

        private readonly AppDbContext _context;
        private readonly IImageStorageService _imageStorageService;
        private readonly ILogger<ShopOwnerService> _logger;

        public ShopOwnerService(
            AppDbContext context,
            IImageStorageService imageStorageService,
            ILogger<ShopOwnerService> logger)
        {
            _context = context;
            _imageStorageService = imageStorageService;
            _logger = logger;
        }

        public async Task<ShopOwnerResponse> CreateShopAsync(
            string userId,
            CreateShopRequest request,
            CancellationToken cancellationToken = default)
        {
            var userExists = await _context.Users
                .AnyAsync(x => x.Id == userId, cancellationToken);

            if (!userExists)
            {
                throw new NotFoundException("User not found.");
            }

            var name = request.Name.Trim();

            ValidateShippingFee(request.DefaultShippingFee);

            var slug = await GenerateUniqueSlugAsync(
                name,
                cancellationToken);

            var shop = new Shop
            {
                OwnerId = userId,
                Name = name,
                Slug = slug,
                Description = NormalizeOptionalString(request.Description),
                DefaultShippingFee = request.DefaultShippingFee,
                Status = ShopStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _context.Shops.Add(shop);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException postgresException &&
                postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                postgresException.ConstraintName == "IX_Shops_Slug")
            {
                throw new ConflictException(
                    "Shop slug already exists. Please try again.");
            }

            return MapToResponse(shop);
        }

        public async Task<List<ShopOwnerResponse>> GetMyShopsAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var shops = await _context.Shops
                .AsNoTracking()
                .Where(x => x.OwnerId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .ToListAsync(cancellationToken);

            return shops.Select(MapToResponse).ToList();
        }

        public async Task<ShopOwnerResponse> GetMyShopByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            var shop = await GetOwnedShopAsync(
                userId,
                id,
                cancellationToken);

            return MapToResponse(shop);
        }

        public async Task<ShopOwnerResponse> UpdateShopAsync(
            string userId,
            long id,
            UpdateShopRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await LockOwnedShopAsync(
                userId,
                id,
                cancellationToken);

            EnsureShopCanBeEdited(shop);

            ValidateShippingFee(request.DefaultShippingFee);

            shop.Name = request.Name.Trim();
            shop.Description = NormalizeOptionalString(request.Description);
            shop.DefaultShippingFee = request.DefaultShippingFee;
            shop.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(shop);
        }

        public async Task<ShopOwnerResponse> UpdateLogoAsync(
            string userId,
            long id,
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            return await UpdateShopImageAsync(
                userId,
                id,
                file,
                true,
                cancellationToken);
        }

        public async Task<ShopOwnerResponse> UpdateBannerAsync(
            string userId,
            long id,
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            return await UpdateShopImageAsync(
                userId,
                id,
                file,
                false,
                cancellationToken);
        }

        public async Task ResubmitShopAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await LockOwnedShopAsync(
                userId,
                id,
                cancellationToken);

            if (shop.Status != ShopStatus.Rejected)
            {
                throw new BadRequestException(
                    "Only rejected shops can be resubmitted.");
            }

            shop.Status = ShopStatus.Pending;
            shop.RejectionReason = null;
            shop.ApprovedAt = null;
            shop.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<Shop> GetOwnedShopAsync(
            string userId,
            long id,
            CancellationToken cancellationToken)
        {
            var shop = await _context.Shops
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id && x.OwnerId == userId,
                    cancellationToken);

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }

        private async Task<Shop> LockOwnedShopAsync(
            string userId,
            long id,
            CancellationToken cancellationToken)
        {
            var shops = await _context.Shops
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM ""Shops""
                    WHERE ""Id"" = {id}
                    AND ""OwnerId"" = {userId}
                    FOR UPDATE")
                .ToListAsync(cancellationToken);

            var shop = shops.SingleOrDefault();

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }

        private static void EnsureShopCanBeEdited(Shop shop)
        {
            if (shop.Status == ShopStatus.Suspended)
            {
                throw new BadRequestException(
                    "Suspended shops cannot be edited.");
            }
        }

        private static void ValidateShippingFee(decimal shippingFee)
        {
            if (shippingFee < 0 ||
                shippingFee > 9999999999999999.99m)
            {
                throw new BadRequestException(
                    "Invalid default shipping fee.");
            }

            if (decimal.Round(shippingFee, 2) != shippingFee)
            {
                throw new BadRequestException(
                    "Shipping fee must not exceed two decimal places.");
            }
        }

        private async Task<string> GenerateUniqueSlugAsync(
            string name,
            CancellationToken cancellationToken)
        {
            var baseSlug = GenerateSlug(name);
            var slug = baseSlug;
            var suffix = 2;

            while (await _context.Shops.AnyAsync(
                x => x.Slug == slug,
                cancellationToken))
            {
                slug = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return slug;
        }

        private static string GenerateSlug(string name)
        {
            var normalized = name
                .Trim()
                .ToLowerInvariant()
                .Replace('đ', 'd')
                .Normalize(NormalizationForm.FormD);

            var builder = new StringBuilder();

            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character)
                    != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }

            var slug = Regex.Replace(
                builder.ToString(),
                @"[^a-z0-9]+",
                "-")
                .Trim('-');

            if (string.IsNullOrWhiteSpace(slug))
            {
                slug = "shop";
            }

            if (slug.Length > 180)
            {
                slug = slug[..180].TrimEnd('-');
            }

            return slug;
        }

        private async Task<ShopOwnerResponse> UpdateShopImageAsync(
            string userId,
            long id,
            IFormFile file,
            bool isLogo,
            CancellationToken cancellationToken)
        {
            var existingShop = await GetOwnedShopAsync(
                userId,
                id,
                cancellationToken);

            EnsureShopCanBeEdited(existingShop);

            var maxFileSize = isLogo
                ? MaxLogoSize
                : MaxBannerSize;

            await ImageValidator.ValidateAsync(
                file,
                maxFileSize,
                cancellationToken);

            var imageType = isLogo ? "logos" : "banners";
            var folder = $"ecommerce-platform/shops/{id}/{imageType}";

            await using var stream = file.OpenReadStream();

            var uploadResult = await _imageStorageService.UploadAsync(
                stream,
                Path.GetFileName(file.FileName),
                folder,
                cancellationToken);

            string? oldPublicId = null;
            ShopOwnerResponse response;
            var commitStarted = false;

            try
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        cancellationToken);

                var shop = await LockOwnedShopAsync(
                    userId,
                    id,
                    cancellationToken);

                EnsureShopCanBeEdited(shop);

                if (isLogo)
                {
                    oldPublicId = shop.LogoPublicId;

                    shop.LogoUrl = uploadResult.Url;
                    shop.LogoPublicId = uploadResult.PublicId;
                }
                else
                {
                    oldPublicId = shop.BannerPublicId;

                    shop.BannerUrl = uploadResult.Url;
                    shop.BannerPublicId = uploadResult.PublicId;
                }

                shop.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                response = MapToResponse(shop);

                commitStarted = true;

                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                if (!commitStarted)
                {
                    await TryDeleteImageAsync(uploadResult.PublicId);
                }
                else
                {
                    _logger.LogError(
                        ex,
                        "Unknown commit outcome for shop {ShopId}, image {PublicId}.",
                        id,
                        uploadResult.PublicId);
                }

                throw;
            }

            if (oldPublicId != uploadResult.PublicId)
            {
                await TryDeleteImageAsync(oldPublicId);
            }

            return response;
        }

        private async Task TryDeleteImageAsync(string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                return;
            }

            try
            {
                using var cancellationTokenSource =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(15));

                await _imageStorageService.DeleteAsync(
                    publicId,
                    cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to delete image {PublicId} from storage.",
                    publicId);
            }
        }

        private static string? NormalizeOptionalString(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        private static ShopOwnerResponse MapToResponse(Shop shop)
        {
            return new ShopOwnerResponse
            {
                Id = shop.Id,
                Name = shop.Name,
                Slug = shop.Slug,
                Description = shop.Description,
                LogoUrl = shop.LogoUrl,
                BannerUrl = shop.BannerUrl,
                Status = shop.Status.ToString(),
                RejectionReason = shop.RejectionReason,
                DefaultShippingFee = shop.DefaultShippingFee,
                CreatedAt = shop.CreatedAt,
                UpdatedAt = shop.UpdatedAt,
                ApprovedAt = shop.ApprovedAt
            };
        }
    }
}