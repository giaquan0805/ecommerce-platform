using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Cart.DTOs;
using ecommerce_platform.Features.Cart.Interfaces;
using Microsoft.EntityFrameworkCore;

using CartEntity = ecommerce_platform.Domain.Entities.Cart;

namespace ecommerce_platform.Features.Cart.Services
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;

        private const int MaxBulkItems = 20;

        public CartService(AppDbContext context)
        {
            _context = context;
        }

        // GET CART
        public async Task<CartResponse> GetCartAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.Items)
                    .ThenInclude(i => i.Variant)
                        .ThenInclude(v => v!.Product)
                            .ThenInclude(p => p!.Shop)
                .Include(c => c.Items)
                    .ThenInclude(i => i.Variant)
                        .ThenInclude(v => v!.Product)
                            .ThenInclude(p => p!.Category)
                .Include(c => c.Items)
                    .ThenInclude(i => i.Variant)
                        .ThenInclude(v => v!.Product)
                            .ThenInclude(p => p!.Images)
                .AsSingleQuery()
                .FirstOrDefaultAsync(
                    c => c.UserId == userId,
                    cancellationToken);

            if (cart == null)
            {
                return new CartResponse();
            }

            var shops = cart.Items
                .GroupBy(i => i.Variant!.Product!.ShopId)
                .Select(group =>
                {
                    var shop = group.First()
                        .Variant!.Product!.Shop!;

                    return new CartShopResponse
                    {
                        ShopId = shop.Id,
                        ShopName = shop.Name,
                        ShopLogoUrl = shop.LogoUrl,
                        DefaultShippingFee =
                            shop.DefaultShippingFee,

                        Items = group
                            .OrderByDescending(i => i.CreatedAt)
                            .ThenByDescending(i => i.Id)
                            .Select(MapCartItem)
                            .ToList()
                    };
                })
                .OrderBy(s => s.ShopName)
                .ThenBy(s => s.ShopId)
                .ToList();

            return new CartResponse
            {
                Id = cart.Id,
                Shops = shops
            };
        }

        // ADD ITEM
        public async Task<CartResponse> AddItemAsync(
            string userId,
            AddCartItemRequest request,
            CancellationToken cancellationToken = default)
        {
            return await AddItemsInternalAsync(
                userId,
                [request],
                cancellationToken);
        }

        // BULK ADD ITEMS
        public async Task<CartResponse> BulkAddItemsAsync(
            string userId,
            BulkAddCartItemsRequest request,
            CancellationToken cancellationToken = default)
        {
            return await AddItemsInternalAsync(
                userId,
                request.Items,
                cancellationToken);
        }

        // UPDATE ITEM
        public async Task<CartResponse> UpdateItemAsync(
            string userId,
            long cartItemId,
            UpdateCartItemRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request.Quantity <= 0)
            {
                throw new BadRequestException(
                    "Quantity must be greater than zero.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var cart = await GetOwnedCartAsync(
                userId,
                cancellationToken);

            var item = cart.Items.FirstOrDefault(
                i => i.Id == cartItemId);

            if (item == null)
            {
                throw new NotFoundException(
                    "Cart item not found.");
            }

            var variant = await GetVariantAsync(
                item.VariantId,
                cancellationToken);

            ValidateVariantAvailability(
                variant,
                request.Quantity);

            item.Quantity = request.Quantity;

            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(
                cancellationToken);

            var response = await GetCartAsync(
                userId,
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return response;
        }

        // REMOVE ITEM
        public async Task RemoveItemAsync(
            string userId,
            long cartItemId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var cart = await GetOwnedCartAsync(
                userId,
                cancellationToken);

            var item = cart.Items.FirstOrDefault(
                i => i.Id == cartItemId);

            if (item == null)
            {
                throw new NotFoundException(
                    "Cart item not found.");
            }

            _context.CartItems.Remove(item);

            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }

        // CLEAR CART
        public async Task ClearCartAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var cart = await _context.Carts
                .FirstOrDefaultAsync(
                    c => c.UserId == userId,
                    cancellationToken);

            if (cart != null)
            {
                await _context.CartItems
                    .Where(i => i.CartId == cart.Id)
                    .ExecuteDeleteAsync(cancellationToken);

                cart.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(
                    cancellationToken);
            }

            await transaction.CommitAsync(
                cancellationToken);
        }

        // PRIVATE: ADD ITEMS INTERNAL
        private async Task<CartResponse> AddItemsInternalAsync(
            string userId,
            IReadOnlyCollection<AddCartItemRequest> requests,
            CancellationToken cancellationToken)
        {
            if (requests == null ||
                requests.Count == 0 ||
                requests.Count > MaxBulkItems)
            {
                throw new BadRequestException(
                    "Request must contain between 1 and 20 items.");
            }

            if (requests.Any(r =>
                r == null ||
                r.VariantId <= 0 ||
                r.Quantity <= 0))
            {
                throw new BadRequestException(
                    "Invalid variant ID or quantity.");
            }

            // Merge duplicate VariantIds
            var requestedItems = requests
                .GroupBy(r => r.VariantId)
                .Select(g => new
                {
                    VariantId = g.Key,
                    Quantity = g.Sum(r => (long)r.Quantity)
                })
                .OrderBy(r => r.VariantId)
                .ToList();

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var cart = await GetOrCreateCartAsync(
                userId,
                cancellationToken);

            var variantIds = requestedItems
                .Select(r => r.VariantId)
                .ToList();

            var variants = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Shop)
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Category)
                .Where(v => variantIds.Contains(v.Id))
                .ToDictionaryAsync(
                    v => v.Id,
                    cancellationToken);

            var now = DateTime.UtcNow;

            foreach (var requestedItem in requestedItems)
            {
                if (!variants.TryGetValue(
                    requestedItem.VariantId,
                    out var variant))
                {
                    throw new NotFoundException(
                        $"Variant {requestedItem.VariantId} not found.");
                }

                var existingItem = cart.Items.FirstOrDefault(
                    i => i.VariantId == requestedItem.VariantId);

                var newQuantity =
                    (long)(existingItem?.Quantity ?? 0) +
                    requestedItem.Quantity;

                if (newQuantity > int.MaxValue)
                {
                    throw new BadRequestException(
                        "Quantity exceeds the allowed limit.");
                }

                ValidateVariantAvailability(
                    variant,
                    (int)newQuantity);

                if (existingItem != null)
                {
                    existingItem.Quantity = (int)newQuantity;
                }
                else
                {
                    cart.Items.Add(new CartItem
                    {
                        VariantId = variant.Id,
                        Quantity = (int)newQuantity,
                        CreatedAt = now
                    });
                }
            }

            cart.UpdatedAt = now;

            await _context.SaveChangesAsync(
                cancellationToken);

            var response = await GetCartAsync(
                userId,
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return response;
        }

        // PRIVATE: LOCK USER
        private async Task LockUserAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            var users = await _context.Users
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "AspNetUsers"
                    WHERE "Id" = {userId}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (users.Count == 0)
            {
                throw new NotFoundException(
                    "User not found.");
            }
        }

        // PRIVATE: GET OWNED CART
        private async Task<CartEntity> GetOwnedCartAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(
                    c => c.UserId == userId,
                    cancellationToken);

            if (cart == null)
            {
                throw new NotFoundException(
                    "Cart not found.");
            }

            return cart;
        }

        // ==================================================
        // PRIVATE: GET OR CREATE CART
        // ==================================================

        private async Task<CartEntity> GetOrCreateCartAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(
                    c => c.UserId == userId,
                    cancellationToken);

            if (cart != null)
            {
                return cart;
            }

            cart = new CartEntity
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Carts.Add(cart);

            return cart;
        }

        // PRIVATE: GET VARIANT
        private async Task<ProductVariant> GetVariantAsync(
            long variantId,
            CancellationToken cancellationToken)
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Shop)
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Category)
                .FirstOrDefaultAsync(
                    v => v.Id == variantId,
                    cancellationToken);

            if (variant == null)
            {
                throw new NotFoundException(
                    "Variant not found.");
            }

            return variant;
        }

        // PRIVATE: VALIDATE VARIANT AVAILABILITY
        private static void ValidateVariantAvailability(
            ProductVariant variant,
            int quantity)
        {
            var reason = GetUnavailableReason(
                variant,
                quantity);

            if (reason != null)
            {
                throw new BadRequestException(
                    $"Variant {variant.Id}: {reason}");
            }
        }

        // PRIVATE: GET UNAVAILABLE REASON
        private static string? GetUnavailableReason(
            ProductVariant variant,
            int quantity)
        {
            var product = variant.Product!;

            if (product.Shop!.Status != ShopStatus.Active)
            {
                return "Shop is currently unavailable.";
            }

            if (!product.Category!.IsActive)
            {
                return "Product category is unavailable.";
            }

            if (product.IsBlockedByAdmin)
            {
                return "Product is currently unavailable.";
            }

            if (product.Status != ProductStatus.Active)
            {
                return "Product is no longer available.";
            }

            if (variant.Status != ProductVariantStatus.Active)
            {
                return "Variant is no longer available.";
            }

            if (variant.StockQuantity <= 0)
            {
                return "Variant is out of stock.";
            }

            if (quantity > variant.StockQuantity)
            {
                return "Insufficient stock quantity.";
            }

            return null;
        }

        // PRIVATE: MAP CART ITEM
        private static CartItemResponse MapCartItem(
            CartItem item)
        {
            var variant = item.Variant!;
            var product = variant.Product!;

            var galleryImages = product.Images
                .Where(i =>
                    i.ImageType == ProductImageType.Gallery)
                .ToList();

            var imageUrl = galleryImages
                .Where(i => string.Equals(
                    i.Color,
                    variant.Color,
                    StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .Select(i => i.ImageUrl)
                .FirstOrDefault();

            imageUrl ??= galleryImages
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .Select(i => i.ImageUrl)
                .FirstOrDefault();

            var unavailableReason = GetUnavailableReason(
                variant,
                item.Quantity);

            return new CartItemResponse
            {
                Id = item.Id,
                ProductId = product.Id,
                VariantId = variant.Id,

                ProductName = product.Name,
                Sku = variant.Sku,
                Size = variant.Size,
                Color = variant.Color,

                ImageUrl = imageUrl,

                UnitPrice = variant.Price,
                Quantity = item.Quantity,
                StockQuantity = variant.StockQuantity,

                IsAvailable = unavailableReason == null,
                UnavailableReason = unavailableReason,

                CreatedAt = item.CreatedAt
            };
        }
    }
}