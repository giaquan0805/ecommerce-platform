using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Products.Services
{
    public class SellerProductService : ISellerProductService
    {
        private readonly AppDbContext _context;

        public SellerProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SellerProductDetailResponse> CreateProductAsync(
            string userId,
            long shopId,
            CreateProductRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await GetOwnedShopAsync(
                userId,
                shopId,
                cancellationToken,
                lockForUpdate: true);

            EnsureShopActive(shop);

            await ValidateCategoryAsync(
                request.CategoryId,
                cancellationToken);

            var name = request.Name.Trim();

            var slug = await GenerateUniqueSlugAsync(
                shopId,
                name,
                cancellationToken);

            var product = new Product
            {
                ShopId = shopId,
                CategoryId = request.CategoryId,
                Name = name,
                Slug = slug,
                Description = NormalizeOptionalText(request.Description),
                Material = NormalizeOptionalText(request.Material),
                Gender = NormalizeOptionalText(request.Gender),
                Status = ProductStatus.Draft,
                IsTryOnEnabled = false,
                IsBlockedByAdmin = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);

            await _context.SaveChangesAsync(cancellationToken);

            var response = await GetProductByIdAsync(
                userId,
                shopId,
                product.Id,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task<PagedResult<SellerProductListResponse>>
            GetProductsAsync(
                string userId,
                long shopId,
                SellerProductQueryParameters query,
                CancellationToken cancellationToken = default)
        {
            await GetOwnedShopAsync(
                userId,
                shopId,
                cancellationToken);

            var products = _context.Products
                .AsNoTracking()
                .Where(p => p.ShopId == shopId);

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = EscapeLikePattern(query.Search.Trim());
                var pattern = $"%{search}%";

                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, pattern, "\\") ||
                    EF.Functions.ILike(p.Slug, pattern, "\\"));
            }

            if (query.CategoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == query.CategoryId.Value);
            }

            if (query.Status.HasValue)
            {
                products = products.Where(p =>
                    p.Status == query.Status.Value);
            }

            if (query.IsBlockedByAdmin.HasValue)
            {
                products = products.Where(p =>
                    p.IsBlockedByAdmin ==
                    query.IsBlockedByAdmin.Value);
            }

            if (query.IsTryOnEnabled.HasValue)
            {
                products = products.Where(p =>
                    p.IsTryOnEnabled ==
                    query.IsTryOnEnabled.Value);
            }

            var totalCount = await products.CountAsync(
                cancellationToken);

            var skip = (long)(query.Page - 1) * query.PageSize;

            if (skip >= totalCount)
            {
                return new PagedResult<SellerProductListResponse>
                {
                    Items = new List<SellerProductListResponse>(),
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = totalCount
                };
            }

            var items = await products
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip((int)skip)
                .Take(query.PageSize)
                .Select(ListProjection)
                .ToListAsync(cancellationToken);

            return new PagedResult<SellerProductListResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<SellerProductDetailResponse>
            GetProductByIdAsync(
                string userId,
                long shopId,
                long productId,
                CancellationToken cancellationToken = default)
        {
            await GetOwnedShopAsync(
                userId,
                shopId,
                cancellationToken);

            var product = await _context.Products
                .AsNoTracking()
                .Where(p =>
                    p.Id == productId &&
                    p.ShopId == shopId)
                .Select(DetailProjection)
                .FirstOrDefaultAsync(cancellationToken);

            return product ?? throw new NotFoundException(
                "Product not found.");
        }

        public async Task<SellerProductDetailResponse>
            UpdateProductAsync(
                string userId,
                long shopId,
                long productId,
                UpdateProductRequest request,
                CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await GetOwnedShopAsync(
                userId,
                shopId,
                cancellationToken,
                lockForUpdate: true);

            EnsureShopActive(shop);

            var product = await GetOwnedProductAsync(
                shopId,
                productId,
                cancellationToken,
                lockForUpdate: true);

            EnsureProductEditable(product);

            await ValidateCategoryAsync(
                request.CategoryId,
                cancellationToken);

            product.CategoryId = request.CategoryId;
            product.Name = request.Name.Trim();
            product.Description =
                NormalizeOptionalText(request.Description);
            product.Material =
                NormalizeOptionalText(request.Material);
            product.Gender =
                NormalizeOptionalText(request.Gender);
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            var response = await GetProductByIdAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        // ==================== PRIVATE METHODS ====================

        private async Task<Shop> GetOwnedShopAsync(
            string userId,
            long shopId,
            CancellationToken cancellationToken,
            bool lockForUpdate = false)
        {
            Shop? shop;

            if (lockForUpdate)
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

                shop = shops.SingleOrDefault();
            }
            else
            {
                shop = await _context.Shops
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s =>
                        s.Id == shopId &&
                        s.OwnerId == userId,
                        cancellationToken);
            }

            return shop ?? throw new NotFoundException(
                "Shop not found.");
        }

        private async Task<Product> GetOwnedProductAsync(
            long shopId,
            long productId,
            CancellationToken cancellationToken,
            bool lockForUpdate = false)
        {
            Product? product;

            if (lockForUpdate)
            {
                var products = await _context.Products
                    .FromSqlInterpolated($"""
                        SELECT *
                        FROM "Products"
                        WHERE "Id" = {productId}
                        AND "ShopId" = {shopId}
                        FOR UPDATE
                        """)
                    .ToListAsync(cancellationToken);

                product = products.SingleOrDefault();
            }
            else
            {
                product = await _context.Products
                    .FirstOrDefaultAsync(p =>
                        p.Id == productId &&
                        p.ShopId == shopId,
                        cancellationToken);
            }

            return product ?? throw new NotFoundException(
                "Product not found.");
        }

        private static void EnsureShopActive(Shop shop)
        {
            if (shop.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    "Only active shops can manage products.");
            }
        }

        private static void EnsureProductEditable(Product product)
        {
            if (product.Status == ProductStatus.Archived)
            {
                throw new BadRequestException(
                    "Archived products cannot be modified.");
            }
        }

        private async Task ValidateCategoryAsync(
            long categoryId,
            CancellationToken cancellationToken)
        {
            var categories = await _context.Categories
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Categories"
                    WHERE "Id" = {categoryId}
                    FOR SHARE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var category = categories.SingleOrDefault();

            if (category == null || !category.IsActive)
            {
                throw new BadRequestException(
                    "Category does not exist or is inactive.");
            }
        }

        private async Task<string> GenerateUniqueSlugAsync(
            long shopId,
            string name,
            CancellationToken cancellationToken)
        {
            var baseSlug = GenerateSlug(name);
            var slug = baseSlug;
            var suffix = 2;

            while (await _context.Products.AnyAsync(p =>
                p.ShopId == shopId &&
                p.Slug == slug,
                cancellationToken))
            {
                slug = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return slug;
        }

        private static string GenerateSlug(string value)
        {
            var normalized = value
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
                slug = "product";
            }

            if (slug.Length > 200)
            {
                slug = slug[..200].TrimEnd('-');
            }

            return slug;
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        // ==================== PROJECTIONS ====================

        private static readonly
            Expression<Func<Product, SellerProductListResponse>>
            ListProjection = p => new SellerProductListResponse
            {
                Id = p.Id,
                ShopId = p.ShopId,
                CategoryId = p.CategoryId,
                CategoryName = p.Category!.Name,
                Name = p.Name,
                Slug = p.Slug,

                PrimaryImageUrl = p.Images
                    .Where(i =>
                        i.ImageType == ProductImageType.Gallery &&
                        i.IsPrimary)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),

                MinPrice = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Min(v => (decimal?)v.Price),

                MaxPrice = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Max(v => (decimal?)v.Price),

                TotalStockQuantity = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Sum(v => (long)v.StockQuantity),

                VariantCount = p.Variants.Count(),

                ActiveVariantCount = p.Variants.Count(v =>
                    v.Status == ProductVariantStatus.Active),

                Status = p.Status.ToString(),
                IsBlockedByAdmin = p.IsBlockedByAdmin,
                IsTryOnEnabled = p.IsTryOnEnabled,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            };

        private static readonly
            Expression<Func<Product, SellerProductDetailResponse>>
            DetailProjection = p => new SellerProductDetailResponse
            {
                Id = p.Id,
                ShopId = p.ShopId,
                ShopName = p.Shop!.Name,
                CategoryId = p.CategoryId,
                CategoryName = p.Category!.Name,
                IsCategoryActive = p.Category.IsActive,

                Name = p.Name,
                Slug = p.Slug,
                Description = p.Description,
                Material = p.Material,
                Gender = p.Gender,

                Status = p.Status.ToString(),
                IsBlockedByAdmin = p.IsBlockedByAdmin,
                BlockReason = p.BlockReason,
                BlockedAt = p.BlockedAt,
                IsTryOnEnabled = p.IsTryOnEnabled,

                MinPrice = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Min(v => (decimal?)v.Price),

                MaxPrice = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Max(v => (decimal?)v.Price),

                TotalStockQuantity = p.Variants
                    .Where(v =>
                        v.Status == ProductVariantStatus.Active)
                    .Sum(v => (long)v.StockQuantity),

                VariantCount = p.Variants.Count(),

                ActiveVariantCount = p.Variants.Count(v =>
                    v.Status == ProductVariantStatus.Active),

                ImageCount = p.Images.Count(),

                PrimaryImageUrl = p.Images
                    .Where(i =>
                        i.ImageType == ProductImageType.Gallery &&
                        i.IsPrimary)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(),

                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            };

        public async Task PublishProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForLifecycleUpdateAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            if (product.Status != ProductStatus.Draft &&
                product.Status != ProductStatus.Hidden)
            {
                throw new BadRequestException(
                    "Only draft or hidden products can be published.");
            }

            if (product.IsBlockedByAdmin)
            {
                throw new BadRequestException(
                    "Products blocked by admin cannot be published.");
            }

            var categories = await _context.Categories
                .FromSqlInterpolated($"""
            SELECT *
            FROM "Categories"
            WHERE "Id" = {product.CategoryId}
            FOR SHARE
            """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var category = categories.SingleOrDefault();

            if (category == null || !category.IsActive)
            {
                throw new BadRequestException(
                    "Product category must be active.");
            }

            var hasActiveVariant =
                await _context.ProductVariants.AnyAsync(v =>
                    v.ProductId == productId &&
                    v.Status == ProductVariantStatus.Active,
                    cancellationToken);

            if (!hasActiveVariant)
            {
                throw new BadRequestException(
                    "Product must have at least one active variant.");
            }

            var hasPrimaryImage =
                await _context.ProductImages.AnyAsync(i =>
                    i.ProductId == productId &&
                    i.ImageType == ProductImageType.Gallery &&
                    i.IsPrimary,
                    cancellationToken);

            if (!hasPrimaryImage)
            {
                throw new BadRequestException(
                    "Product must have a primary gallery image.");
            }

            if (product.IsTryOnEnabled)
            {
                await ValidateTryOnRequirementsAsync(
                    productId,
                    cancellationToken);
            }

            product.Status = ProductStatus.Active;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task UnpublishProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForLifecycleUpdateAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            if (product.Status != ProductStatus.Active)
            {
                throw new BadRequestException(
                    "Only active products can be unpublished.");
            }

            product.Status = ProductStatus.Hidden;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task ArchiveProductAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForLifecycleUpdateAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            if (product.Status != ProductStatus.Draft &&
                product.Status != ProductStatus.Hidden)
            {
                throw new BadRequestException(
                    "Only draft or hidden products can be archived.");
            }

            product.Status = ProductStatus.Archived;
            product.IsTryOnEnabled = false;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task EnableTryOnAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForLifecycleUpdateAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            if (product.IsTryOnEnabled)
            {
                throw new BadRequestException(
                    "Try-on is already enabled.");
            }

            await ValidateTryOnRequirementsAsync(
                productId,
                cancellationToken);

            product.IsTryOnEnabled = true;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DisableTryOnAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForLifecycleUpdateAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            if (!product.IsTryOnEnabled)
            {
                throw new BadRequestException(
                    "Try-on is already disabled.");
            }

            product.IsTryOnEnabled = false;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<Product> GetProductForLifecycleUpdateAsync(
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
                    "Only active shops can manage product lifecycle.");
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

        private async Task ValidateTryOnRequirementsAsync(
            long productId,
            CancellationToken cancellationToken)
        {
            var activeColors = await _context.ProductVariants
                .AsNoTracking()
                .Where(v =>
                    v.ProductId == productId &&
                    v.Status == ProductVariantStatus.Active)
                .Select(v => v.Color.ToUpper())
                .Distinct()
                .ToListAsync(cancellationToken);

            if (activeColors.Count == 0)
            {
                throw new BadRequestException(
                    "At least one active variant is required for try-on.");
            }

            var tryOnColors = await _context.ProductImages
                .AsNoTracking()
                .Where(i =>
                    i.ProductId == productId &&
                    i.ImageType == ProductImageType.TryOnFront &&
                    i.Color != null)
                .Select(i => i.Color!.ToUpper())
                .Distinct()
                .ToListAsync(cancellationToken);

            var missingColors = activeColors
                .Except(tryOnColors, StringComparer.OrdinalIgnoreCase)
                .OrderBy(color => color)
                .ToList();

            if (missingColors.Count > 0)
            {
                throw new BadRequestException(
                    $"Missing TryOnFront images for colors: " +
                    $"{string.Join(", ", missingColors)}.");
            }
        }
    }
}