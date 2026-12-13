using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Products.DTOs.Admin;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Products.Services
{
    public class AdminProductService : IAdminProductService
    {
        private readonly AppDbContext _context;

        public AdminProductService(AppDbContext context)
        {
            _context = context;
        }

        // ==================== GET LIST ====================

        public async Task<PagedResult<AdminProductListResponse>>
            GetProductsAsync(
                AdminProductQueryParameters query,
                CancellationToken cancellationToken = default)
        {
            var products = _context.Products
                .AsNoTracking()
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = EscapeLikePattern(
                    query.Search.Trim());

                var pattern = $"%{search}%";

                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, pattern, "\\") ||
                    EF.Functions.ILike(p.Slug, pattern, "\\") ||
                    EF.Functions.ILike(p.Shop!.Name, pattern, "\\"));
            }

            // Filter by Shop
            if (query.ShopId.HasValue)
            {
                products = products.Where(p =>
                    p.ShopId == query.ShopId.Value);
            }

            // Filter by Category
            if (query.CategoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == query.CategoryId.Value);
            }

            // Filter by Status
            if (query.Status.HasValue)
            {
                products = products.Where(p =>
                    p.Status == query.Status.Value);
            }

            // Filter by moderation status
            if (query.IsBlockedByAdmin.HasValue)
            {
                products = products.Where(p =>
                    p.IsBlockedByAdmin ==
                    query.IsBlockedByAdmin.Value);
            }

            // Filter by Try-On setting
            if (query.IsTryOnEnabled.HasValue)
            {
                products = products.Where(p =>
                    p.IsTryOnEnabled ==
                    query.IsTryOnEnabled.Value);
            }

            var totalCount = await products.CountAsync(
                cancellationToken);

            var skip = ((long)query.Page - 1) * query.PageSize;

            if (skip >= totalCount)
            {
                return new PagedResult<AdminProductListResponse>
                {
                    Items = new(),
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
                .Select(ProductListProjection)
                .ToListAsync(cancellationToken);

            return new PagedResult<AdminProductListResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        // ==================== GET DETAIL ====================

        public async Task<AdminProductDetailResponse>
            GetProductByIdAsync(
                long productId,
                CancellationToken cancellationToken = default)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Where(p => p.Id == productId)
                .Select(ProductDetailProjection)
                .FirstOrDefaultAsync(cancellationToken);

            return product ?? throw new NotFoundException(
                "Product not found.");
        }

        // ==================== BLOCK ====================

        public async Task BlockProductAsync(
            long productId,
            BlockProductRequest request,
            CancellationToken cancellationToken = default)
        {
            var reason = request.Reason?.Trim();

            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length > 500)
            {
                throw new BadRequestException(
                    "A valid block reason is required.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForUpdateAsync(
                productId,
                cancellationToken);

            if (product.Status == ProductStatus.Archived)
            {
                throw new BadRequestException(
                    "Archived products cannot be blocked.");
            }

            if (product.IsBlockedByAdmin)
            {
                throw new BadRequestException(
                    "Product is already blocked.");
            }

            var now = DateTime.UtcNow;

            product.IsBlockedByAdmin = true;
            product.BlockReason = reason;
            product.BlockedAt = now;
            product.UpdatedAt = now;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // ==================== UNBLOCK ====================

        public async Task UnblockProductAsync(
            long productId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var product = await GetProductForUpdateAsync(
                productId,
                cancellationToken);

            if (product.Status == ProductStatus.Archived)
            {
                throw new BadRequestException(
                    "Archived products cannot be unblocked.");
            }

            if (!product.IsBlockedByAdmin)
            {
                throw new BadRequestException(
                    "Product is not blocked.");
            }

            product.IsBlockedByAdmin = false;
            product.BlockReason = null;
            product.BlockedAt = null;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // ==================== HELPERS ====================

        private async Task<Product> GetProductForUpdateAsync(
            long productId,
            CancellationToken cancellationToken)
        {
            var shopId = await _context.Products
                .AsNoTracking()
                .Where(p => p.Id == productId)
                .Select(p => (long?)p.ShopId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!shopId.HasValue)
            {
                throw new NotFoundException(
                    "Product not found.");
            }

            var shops = await _context.Shops
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Shops"
                    WHERE "Id" = {shopId.Value}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (shops.Count == 0)
            {
                throw new NotFoundException(
                    "Shop not found.");
            }

            var products = await _context.Products
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Products"
                    WHERE "Id" = {productId}
                    AND "ShopId" = {shopId.Value}
                    FOR UPDATE
                    """)
                .ToListAsync(cancellationToken);

            return products.SingleOrDefault()
                ?? throw new NotFoundException(
                    "Product not found.");
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        // ==================== LIST PROJECTION ====================

        private static readonly
            Expression<Func<Product, AdminProductListResponse>>
            ProductListProjection = p => new AdminProductListResponse
            {
                Id = p.Id,
                ShopId = p.ShopId,
                ShopName = p.Shop!.Name,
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

        // ==================== DETAIL PROJECTION ====================

        private static readonly
            Expression<Func<Product, AdminProductDetailResponse>>
            ProductDetailProjection = p => new AdminProductDetailResponse
            {
                Id = p.Id,
                ShopId = p.ShopId,
                ShopName = p.Shop!.Name,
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
                UpdatedAt = p.UpdatedAt,

                OwnerId = p.Shop!.OwnerId,
                OwnerFullName = p.Shop!.Owner!.FullName,
                OwnerEmail = p.Shop!.Owner!.Email,
                ShopStatus = p.Shop!.Status.ToString(),
                IsCategoryActive = p.Category!.IsActive,

                Description = p.Description,
                Material = p.Material,
                Gender = p.Gender,
                BlockReason = p.BlockReason,
                BlockedAt = p.BlockedAt,

                Variants = p.Variants
                    .OrderBy(v => v.Color)
                    .ThenBy(v => v.Size)
                    .ThenBy(v => v.Id)
                    .Select(v => new SellerProductVariantResponse
                    {
                        Id = v.Id,
                        ProductId = v.ProductId,
                        Sku = v.Sku,
                        Size = v.Size,
                        Color = v.Color,
                        Price = v.Price,
                        StockQuantity = v.StockQuantity,
                        Status = v.Status.ToString(),
                        CreatedAt = v.CreatedAt
                    })
                    .ToList(),

                Images = p.Images
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new SellerProductImageResponse
                    {
                        Id = i.Id,
                        ProductId = i.ProductId,
                        Color = i.Color,
                        ImageUrl = i.ImageUrl,
                        ImageType = i.ImageType.ToString(),
                        IsPrimary = i.IsPrimary,
                        SortOrder = i.SortOrder,
                        AltText = i.AltText
                    })
                    .ToList()
            };
    }
}