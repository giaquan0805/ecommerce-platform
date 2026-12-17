using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Products.DTOs.Seller;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ecommerce_platform.Features.Products.Services
{
    public class SellerProductVariantService
        : ISellerProductVariantService
    {
        private readonly AppDbContext _context;

        public SellerProductVariantService(AppDbContext context)
        {
            _context = context;
        }

        // ==================== CREATE ====================

        public async Task<SellerProductVariantResponse> CreateVariantAsync(
            string userId,
            long shopId,
            long productId,
            CreateProductVariantRequest request,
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

            var sku = request.Sku.Trim().ToUpperInvariant();
            var size = request.Size.Trim().ToUpperInvariant();
            var color = request.Color.Trim().ToUpperInvariant();

            ValidatePrice(request.Price);
            ValidateStock(request.StockQuantity);

            var skuExists = await _context.ProductVariants
                .AnyAsync(v => v.Sku.ToUpper() == sku,
                    cancellationToken);

            if (skuExists)
            {
                throw new ConflictException(
                    "SKU already exists.");
            }

            var variantExists = await _context.ProductVariants
                .AnyAsync(v =>
                    v.ProductId == productId &&
                    v.Size.ToUpper() == size &&
                    v.Color.ToUpper() == color,
                    cancellationToken);

            if (variantExists)
            {
                throw new ConflictException(
                    "A variant with the same size and color already exists.");
            }

            await EnsureTryOnImageAsync(
                product,
                color,
                cancellationToken);

            var variant = new ProductVariant
            {
                ProductId = productId,
                Sku = sku,
                Size = size,
                Color = color,
                Price = request.Price,
                StockQuantity = request.StockQuantity,
                Status = ProductVariantStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductVariants.Add(variant);

            product.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException postgresException &&
                postgresException.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
            {
                throw new ConflictException(
                    "SKU or variant combination already exists.");
            }

            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(variant);
        }

        // ==================== READ ====================

        public async Task<List<SellerProductVariantResponse>>
            GetVariantsAsync(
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

            return await _context.ProductVariants
                .AsNoTracking()
                .Where(v => v.ProductId == productId)
                .OrderBy(v => v.Color)
                .ThenBy(v => v.Size)
                .ThenBy(v => v.Id)
                .Select(VariantProjection)
                .ToListAsync(cancellationToken);
        }

        public async Task<SellerProductVariantResponse>
            GetVariantByIdAsync(
                string userId,
                long shopId,
                long productId,
                long variantId,
                CancellationToken cancellationToken = default)
        {
            await EnsureProductOwnershipAsync(
                userId,
                shopId,
                productId,
                cancellationToken);

            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Where(v =>
                    v.Id == variantId &&
                    v.ProductId == productId)
                .Select(VariantProjection)
                .FirstOrDefaultAsync(cancellationToken);

            return variant ?? throw new NotFoundException(
                "Product variant not found.");
        }

        // ==================== UPDATE PRICE ====================

        public async Task<SellerProductVariantResponse>
            UpdateVariantAsync(
                string userId,
                long shopId,
                long productId,
                long variantId,
                UpdateProductVariantRequest request,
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

            var variant = await GetVariantForUpdateAsync(
                productId,
                variantId,
                cancellationToken);

            ValidatePrice(request.Price);

            variant.Price = request.Price;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(variant);
        }

        // ==================== UPDATE STOCK ====================

        public async Task<SellerProductVariantResponse>
            UpdateStockAsync(
                string userId,
                long shopId,
                long productId,
                long variantId,
                UpdateVariantStockRequest request,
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

            var variant = await GetVariantForUpdateAsync(
                productId,
                variantId,
                cancellationToken);

            if (!request.StockQuantity.HasValue)
            {
                throw new BadRequestException(
                    "Stock quantity is required.");
            }

            ValidateStock(request.StockQuantity.Value);

            if (!request.ExpectedStockQuantity.HasValue ||
                request.ExpectedStockQuantity.Value < 0)
            {
                throw new BadRequestException(
                    "Expected stock quantity is required.");
            }

            if (variant.StockQuantity != request.ExpectedStockQuantity.Value)
            {
                throw new ConflictException(
                    "Stock quantity has changed. Please refresh and try again.");
            }

            variant.StockQuantity = request.StockQuantity.Value;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(variant);
        }

        // ==================== ACTIVATE ====================

        public async Task ActivateVariantAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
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

            var variant = await GetVariantForUpdateAsync(
                productId,
                variantId,
                cancellationToken);

            if (variant.Status == ProductVariantStatus.Active)
            {
                throw new BadRequestException(
                    "Variant is already active.");
            }

            ValidatePrice(variant.Price);
            ValidateStock(variant.StockQuantity);

            await EnsureTryOnImageAsync(
                product,
                variant.Color,
                cancellationToken);

            variant.Status = ProductVariantStatus.Active;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // ==================== DEACTIVATE ====================

        public async Task DeactivateVariantAsync(
            string userId,
            long shopId,
            long productId,
            long variantId,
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

            var variant = await GetVariantForUpdateAsync(
                productId,
                variantId,
                cancellationToken);

            if (variant.Status == ProductVariantStatus.Inactive)
            {
                throw new BadRequestException(
                    "Variant is already inactive.");
            }

            if (product.Status == ProductStatus.Active)
            {
                var hasOtherActiveVariant =
                    await _context.ProductVariants.AnyAsync(v =>
                        v.ProductId == productId &&
                        v.Id != variantId &&
                        v.Status == ProductVariantStatus.Active,
                        cancellationToken);

                if (!hasOtherActiveVariant)
                {
                    throw new BadRequestException(
                        "Cannot deactivate the last active variant " +
                        "of an active product.");
                }
            }

            variant.Status = ProductVariantStatus.Inactive;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        // ==================== OWNERSHIP ====================

        private async Task EnsureProductOwnershipAsync(
            string userId,
            long shopId,
            long productId,
            CancellationToken cancellationToken)
        {
            var exists = await _context.Products
                .AsNoTracking()
                .AnyAsync(p =>
                    p.Id == productId &&
                    p.ShopId == shopId &&
                    p.Shop!.OwnerId == userId,
                    cancellationToken);

            if (!exists)
            {
                throw new NotFoundException(
                    "Product not found.");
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
                    "Only active shops can manage product variants.");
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

        private async Task<ProductVariant> GetVariantForUpdateAsync(
            long productId,
            long variantId,
            CancellationToken cancellationToken)
        {
            var variants = await _context.ProductVariants
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "ProductVariants"
                    WHERE "Id" = {variantId}
                    AND "ProductId" = {productId}
                    FOR UPDATE
                    """)
                .ToListAsync(cancellationToken);

            return variants.SingleOrDefault()
                ?? throw new NotFoundException(
                    "Product variant not found.");
        }

        // ==================== VALIDATION ====================

        private static void ValidatePrice(decimal price)
        {
            if (price <= 0 ||
                price > 9999999999999999.99m)
            {
                throw new BadRequestException(
                    "Price must be greater than zero and within the allowed range.");
            }

            if (decimal.Round(price, 2) != price)
            {
                throw new BadRequestException(
                    "Price cannot have more than two decimal places.");
            }
        }

        private static void ValidateStock(int stockQuantity)
        {
            if (stockQuantity < 0)
            {
                throw new BadRequestException(
                    "Stock quantity cannot be negative.");
            }
        }

        private async Task EnsureTryOnImageAsync(
            Product product,
            string color,
            CancellationToken cancellationToken)
        {
            if (!product.IsTryOnEnabled)
            {
                return;
            }

            var normalizedColor = color.Trim().ToUpperInvariant();

            var hasTryOnImage = await _context.ProductImages
                .AnyAsync(i =>
                    i.ProductId == product.Id &&
                    i.ImageType == ProductImageType.TryOnFront &&
                    i.Color != null &&
                    i.Color.ToUpper() == normalizedColor,
                    cancellationToken);

            if (!hasTryOnImage)
            {
                throw new BadRequestException(
                    $"A TryOnFront image is required for color '{color}'.");
            }
        }

        // ==================== MAPPING ====================

        private static SellerProductVariantResponse MapToResponse(
            ProductVariant variant)
        {
            return new SellerProductVariantResponse
            {
                Id = variant.Id,
                ProductId = variant.ProductId,
                Sku = variant.Sku,
                Size = variant.Size,
                Color = variant.Color,
                Price = variant.Price,
                StockQuantity = variant.StockQuantity,
                Status = variant.Status.ToString(),
                CreatedAt = variant.CreatedAt
            };
        }

        private static readonly
            Expression<Func<ProductVariant, SellerProductVariantResponse>>
            VariantProjection = v => new SellerProductVariantResponse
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
            };
    }
}