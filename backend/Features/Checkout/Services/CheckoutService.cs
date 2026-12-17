using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Checkout.DTOs;
using ecommerce_platform.Features.Checkout.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

using CheckoutEntity = ecommerce_platform.Domain.Entities.Checkout;

namespace ecommerce_platform.Features.Checkout.Services
{
    public class CheckoutService : ICheckoutService
    {
        private readonly AppDbContext _context;

        private const int MaxCheckoutItems = 100;

        private const decimal MaxAmount =
            9999999999999999.99m;

        public CheckoutService(AppDbContext context)
        {
            _context = context;
        }

        // ==================================================
        // CHECKOUT PREVIEW
        // ==================================================

        public async Task<CheckoutPreviewResponse> PreviewAsync(
            string userId,
            CheckoutPreviewRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidatePreviewRequest(request);

            var address = await GetAddressAsync(
                userId,
                request.AddressId,
                cancellationToken);

            var items = await GetSelectedCartItemsAsync(
                userId,
                request.CartItemIds,
                cancellationToken);

            return BuildPreview(address, items);
        }

        // ==================================================
        // CREATE CHECKOUT
        // ==================================================

        public async Task<CheckoutResponse> CreateCheckoutAsync(
            string userId,
            CreateCheckoutRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateCreateRequest(request);

            var requestHash = GenerateRequestHash(request);

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            // Kiểm tra Idempotency trước khi truy vấn CartItems
            var existingCheckout = await _context.Checkouts
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.IdempotencyKey == request.IdempotencyKey,
                    cancellationToken);

            if (existingCheckout != null)
            {
                if (existingCheckout.UserId != userId ||
                    existingCheckout.RequestHash != requestHash)
                {
                    throw new ConflictException(
                        "Idempotency key has already been used.");
                }

                var existingResponse = await GetCheckoutByIdAsync(
                    userId,
                    existingCheckout.Id,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return existingResponse;
            }

            var address = await GetAddressAsync(
                userId,
                request.AddressId,
                cancellationToken);

            // Lấy thông tin ban đầu để xác định dữ liệu cần khóa
            var selectedItems = await GetSelectedCartItemsAsync(
                userId,
                request.CartItemIds,
                cancellationToken);

            await LockCheckoutResourcesAsync(
                selectedItems,
                cancellationToken);

            // Đọc lại dữ liệu sau khi đã nhận được Lock
            selectedItems = await GetSelectedCartItemsAsync(
                userId,
                request.CartItemIds,
                cancellationToken);

            var preview = BuildPreview(
                address,
                selectedItems);

            if (!string.Equals(
                preview.PreviewHash,
                request.PreviewHash,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ConflictException(
                    "Checkout information has changed. Please preview again.");
            }

            if (preview.TotalAmount != request.ExpectedTotalAmount)
            {
                throw new ConflictException(
                    "Checkout total has changed. Please preview again.");
            }

            var now = DateTime.UtcNow;

            var checkout = new CheckoutEntity
            {
                UserId = userId,

                ReceiverName = preview.ReceiverName,
                ReceiverPhone = preview.ReceiverPhone,
                ShippingAddress = preview.ShippingAddress,

                TotalAmount = preview.TotalAmount,
                PaymentMethod = request.PaymentMethod!.Value,

                IdempotencyKey = request.IdempotencyKey,
                RequestHash = requestHash,

                CreatedAt = now
            };

            // Tạo một Order cho mỗi Shop
            foreach (var shop in preview.Shops)
            {
                var order = new Order
                {
                    ShopId = shop.ShopId,

                    Subtotal = shop.Subtotal,
                    ShippingFee = shop.ShippingFee,
                    TotalAmount = shop.TotalAmount,

                    Status = OrderStatus.Pending,
                    CreatedAt = now
                };

                // Tạo OrderItems và lưu Snapshot
                foreach (var item in shop.Items)
                {
                    order.Items.Add(new OrderItem
                    {
                        VariantId = item.VariantId,

                        ProductName = item.ProductName,
                        ProductImageUrl = item.ImageUrl,

                        Sku = item.Sku,
                        Size = item.Size,
                        Color = item.Color,

                        UnitPrice = item.UnitPrice,
                        Quantity = item.Quantity,
                        TotalPrice = item.TotalPrice
                    });
                }

                // Tạo Payment
                order.Payment = new Payment
                {
                    Method = request.PaymentMethod.Value,
                    Amount = order.TotalAmount,
                    Status = PaymentStatus.Pending,
                    CreatedAt = now
                };

                // Tạo lịch sử trạng thái ban đầu
                order.StatusHistories.Add(new OrderStatusHistory
                {
                    OldStatus = null,
                    NewStatus = OrderStatus.Pending,

                    ChangedByUserId = userId,
                    ChangedAt = now,

                    Note = "Order created."
                });

                checkout.Orders.Add(order);
            }

            _context.Checkouts.Add(checkout);

            // Trừ tồn kho
            await DeductStockAsync(
                selectedItems,
                cancellationToken);

            // Chỉ xóa những CartItems được chọn
            var deletedCount = await _context.CartItems
                .Where(i =>
                    i.Cart!.UserId == userId &&
                    request.CartItemIds.Contains(i.Id))
                .ExecuteDeleteAsync(cancellationToken);

            if (deletedCount != request.CartItemIds.Count)
            {
                throw new ConflictException(
                    "Cart items have changed.");
            }

            // Cập nhật thời gian thay đổi Cart
            await _context.Carts
                .Where(c => c.UserId == userId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        c => c.UpdatedAt,
                        (DateTime?)now),
                    cancellationToken);

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pgEx &&
                      pgEx.SqlState == PostgresErrorCodes.UniqueViolation &&
                      pgEx.ConstraintName == "IX_Checkouts_IdempotencyKey")
            {
                throw new ConflictException(
                    "Idempotency key has already been used.");
            }

            var response = await GetCheckoutByIdAsync(
                userId,
                checkout.Id,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        // ==================================================
        // GET CHECKOUT BY ID
        // ==================================================

        public async Task<CheckoutResponse> GetCheckoutByIdAsync(
            string userId,
            long checkoutId,
            CancellationToken cancellationToken = default)
        {
            var checkout = await _context.Checkouts
                .AsNoTracking()
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Shop)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Items)
                .Include(c => c.Orders)
                    .ThenInclude(o => o.Payment)
                .AsSingleQuery()
                .FirstOrDefaultAsync(
                    c => c.Id == checkoutId &&
                         c.UserId == userId,
                    cancellationToken);

            if (checkout == null)
            {
                throw new NotFoundException(
                    "Checkout not found.");
            }

            return new CheckoutResponse
            {
                Id = checkout.Id,

                ReceiverName = checkout.ReceiverName,
                ReceiverPhone = checkout.ReceiverPhone,
                ShippingAddress = checkout.ShippingAddress,

                PaymentMethod = checkout.PaymentMethod.ToString(),
                TotalAmount = checkout.TotalAmount,

                IdempotencyKey = checkout.IdempotencyKey,
                CreatedAt = checkout.CreatedAt,

                Orders = checkout.Orders
                    .OrderBy(o => o.Id)
                    .Select(o => new CheckoutOrderResponse
                    {
                        Id = o.Id,

                        ShopId = o.ShopId,
                        ShopName = o.Shop!.Name,

                        Subtotal = o.Subtotal,
                        ShippingFee = o.ShippingFee,
                        TotalAmount = o.TotalAmount,

                        Status = o.Status.ToString(),
                        PaymentStatus = o.Payment!.Status.ToString(),

                        TotalItems = o.Items.Count,

                        TotalQuantity = o.Items.Sum(
                            i => (long)i.Quantity),

                        CreatedAt = o.CreatedAt
                    })
                    .ToList()
            };
        }

        // ==================================================
        // PRIVATE: VALIDATE REQUESTS
        // ==================================================

        private static void ValidatePreviewRequest(
            CheckoutPreviewRequest request)
        {
            if (request.CartItemIds == null ||
                request.CartItemIds.Count == 0 ||
                request.CartItemIds.Count > MaxCheckoutItems)
            {
                throw new BadRequestException(
                    "Checkout must contain between 1 and 100 items.");
            }

            if (request.CartItemIds.Any(id => id <= 0))
            {
                throw new BadRequestException(
                    "Invalid cart item ID.");
            }

            if (request.CartItemIds.Distinct().Count() !=
                request.CartItemIds.Count)
            {
                throw new BadRequestException(
                    "Duplicate cart item IDs are not allowed.");
            }

            if (request.AddressId <= 0)
            {
                throw new BadRequestException(
                    "Invalid address ID.");
            }
        }

        private static void ValidateCreateRequest(
            CreateCheckoutRequest request)
        {
            ValidatePreviewRequest(request);

            if (request.IdempotencyKey == Guid.Empty)
            {
                throw new BadRequestException(
                    "Idempotency key is required.");
            }

            // Stage 09 chỉ hỗ trợ COD
            if (request.PaymentMethod != PaymentMethod.COD)
            {
                throw new BadRequestException(
                    "Only COD payment is currently supported.");
            }

            if (!request.ExpectedTotalAmount.HasValue ||
                request.ExpectedTotalAmount.Value < 0 ||
                request.ExpectedTotalAmount.Value > MaxAmount)
            {
                throw new BadRequestException(
                    "Invalid expected total amount.");
            }

            var amount = request.ExpectedTotalAmount.Value;

            if (decimal.Round(amount, 2) != amount)
            {
                throw new BadRequestException(
                    "Amount cannot have more than two decimal places.");
            }
        }

        // ==================================================
        // PRIVATE: GENERATE REQUEST HASH
        // ==================================================

        private static string GenerateRequestHash(
            CreateCheckoutRequest request)
        {
            var itemIds = string.Join(
                ",",
                request.CartItemIds
                    .OrderBy(id => id)
                    .Select(id => id.ToString(
                        CultureInfo.InvariantCulture)));

            var addressId = request.AddressId.ToString(
                CultureInfo.InvariantCulture);

            var paymentMethod = request.PaymentMethod!.Value;

            var expectedAmount = request.ExpectedTotalAmount!
                .Value
                .ToString("F2", CultureInfo.InvariantCulture);

            var previewHash = request.PreviewHash.ToUpperInvariant();

            var content =
                $"{itemIds}|{addressId}|{paymentMethod}|" +
                $"{expectedAmount}|{previewHash}";

            var bytes = Encoding.UTF8.GetBytes(content);

            return Convert.ToHexString(
                SHA256.HashData(bytes));
        }

        // ==================================================
        // PRIVATE: GET ADDRESS
        // ==================================================

        private async Task<UserAddress> GetAddressAsync(
            string userId,
            long addressId,
            CancellationToken cancellationToken)
        {
            var address = await _context.UserAddresses
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    a => a.Id == addressId &&
                         a.UserId == userId,
                    cancellationToken);

            if (address == null)
            {
                throw new NotFoundException(
                    "Shipping address not found.");
            }

            return address;
        }

        // ==================================================
        // PRIVATE: GET SELECTED CART ITEMS
        // ==================================================

        private async Task<List<CartItem>> GetSelectedCartItemsAsync(
            string userId,
            List<long> cartItemIds,
            CancellationToken cancellationToken)
        {
            var items = await _context.CartItems
                .AsNoTracking()
                .Include(i => i.Variant)
                    .ThenInclude(v => v!.Product)
                        .ThenInclude(p => p!.Shop)
                .Include(i => i.Variant)
                    .ThenInclude(v => v!.Product)
                        .ThenInclude(p => p!.Category)
                .Include(i => i.Variant)
                    .ThenInclude(v => v!.Product)
                        .ThenInclude(p => p!.Images)
                .Where(i =>
                    i.Cart!.UserId == userId &&
                    cartItemIds.Contains(i.Id))
                .AsSingleQuery()
                .OrderBy(i => i.Id)
                .ToListAsync(cancellationToken);

            if (items.Count != cartItemIds.Count)
            {
                throw new NotFoundException(
                    "One or more cart items were not found.");
            }

            return items;
        }

        // ==================================================
        // PRIVATE: BUILD CHECKOUT PREVIEW
        // ==================================================

        private static CheckoutPreviewResponse BuildPreview(
            UserAddress address,
            List<CartItem> items)
        {
            foreach (var item in items)
            {
                ValidateCartItem(item);
            }

            var shops = items
                .GroupBy(i => i.Variant!.Product!.ShopId)
                .Select(group =>
                {
                    var shop = group.First()
                        .Variant!.Product!.Shop!;

                    return new CheckoutShopResponse
                    {
                        ShopId = shop.Id,
                        ShopName = shop.Name,
                        ShopLogoUrl = shop.LogoUrl,

                        ShippingFee = shop.DefaultShippingFee,

                        Items = group
                            .Select(MapCheckoutItem)
                            .ToList()
                    };
                })
                .OrderBy(s => s.ShopId)
                .ToList();

            var response = new CheckoutPreviewResponse
            {
                AddressId = address.Id,

                ReceiverName = address.ReceiverName,
                ReceiverPhone = address.ReceiverPhone,

                ShippingAddress =
                    $"{address.AddressLine}, " +
                    $"{address.Ward}, {address.Province}",

                Shops = shops
            };

            ValidateAmounts(response);
            response.PreviewHash = GeneratePreviewHash(response);

            return response;
        }

        // ==================================================
        // PRIVATE: VALIDATE CART ITEM
        // ==================================================

        private static void ValidateCartItem(CartItem item)
        {
            var variant = item.Variant!;
            var product = variant.Product!;

            if (product.Shop!.Status != ShopStatus.Active)
            {
                throw new BadRequestException(
                    $"Shop for cart item {item.Id} is unavailable.");
            }

            if (!product.Category!.IsActive)
            {
                throw new BadRequestException(
                    $"Category for cart item {item.Id} is unavailable.");
            }

            if (product.IsBlockedByAdmin ||
                product.Status != ProductStatus.Active)
            {
                throw new BadRequestException(
                    $"Product for cart item {item.Id} is unavailable.");
            }

            if (variant.Status != ProductVariantStatus.Active)
            {
                throw new BadRequestException(
                    $"Variant for cart item {item.Id} is unavailable.");
            }

            if (item.Quantity <= 0)
            {
                throw new BadRequestException(
                    $"Invalid quantity for cart item {item.Id}.");
            }

            if (variant.StockQuantity < item.Quantity)
            {
                throw new ConflictException(
                    $"Insufficient stock for cart item {item.Id}.");
            }

            if (variant.Price <= 0 ||
                variant.Price > MaxAmount)
            {
                throw new BadRequestException(
                    $"Invalid price for cart item {item.Id}.");
            }
        }

        // ==================================================
        // PRIVATE: VALIDATE AMOUNTS
        // ==================================================

        private static void ValidateAmounts(
            CheckoutPreviewResponse response)
        {
            foreach (var shop in response.Shops)
            {
                foreach (var item in shop.Items)
                {
                    if (item.TotalPrice > MaxAmount)
                    {
                        throw new BadRequestException(
                            "Order item amount exceeds the allowed limit.");
                    }
                }

                if (shop.ShippingFee < 0 ||
                    shop.ShippingFee > MaxAmount ||
                    shop.Subtotal > MaxAmount ||
                    shop.TotalAmount > MaxAmount)
                {
                    throw new BadRequestException(
                        "Order amount exceeds the allowed limit.");
                }
            }

            if (response.TotalAmount > MaxAmount)
            {
                throw new BadRequestException(
                    "Checkout amount exceeds the allowed limit.");
            }
        }

        // ==================================================
        // PRIVATE: MAP CHECKOUT ITEM
        // ==================================================

        private static CheckoutItemResponse MapCheckoutItem(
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

            return new CheckoutItemResponse
            {
                CartItemId = item.Id,

                ProductId = product.Id,
                VariantId = variant.Id,

                ProductName = product.Name,
                Sku = variant.Sku,
                Size = variant.Size,
                Color = variant.Color,

                ImageUrl = imageUrl,

                UnitPrice = variant.Price,
                Quantity = item.Quantity,
                StockQuantity = variant.StockQuantity
            };
        }

        // ==================================================
        // PRIVATE: LOCK USER
        // ==================================================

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

        // ==================================================
        // PRIVATE: LOCK CHECKOUT RESOURCES
        // ==================================================

        private async Task LockCheckoutResourcesAsync(
            List<CartItem> items,
            CancellationToken cancellationToken)
        {
            var shopIds = items
                .Select(i => i.Variant!.Product!.ShopId)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            var productIds = items
                .Select(i => i.Variant!.ProductId)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            var variantIds = items
                .Select(i => i.VariantId)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            // 1. Lock Shops
            await _context.Shops
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Shops"
                    WHERE "Id" = ANY({shopIds})
                    ORDER BY "Id"
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            // 2. Lock Products
            var products = await _context.Products
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Products"
                    WHERE "Id" = ANY({productIds})
                    ORDER BY "Id"
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            // Lấy CategoryId mới nhất sau khi khóa Product
            var categoryIds = products
                .Select(p => p.CategoryId)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            // 3. Lock Categories
            await _context.Categories
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "Categories"
                    WHERE "Id" = ANY({categoryIds})
                    ORDER BY "Id"
                    FOR SHARE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            // 4. Lock Variants
            await _context.ProductVariants
                .FromSqlInterpolated($"""
                    SELECT *
                    FROM "ProductVariants"
                    WHERE "Id" = ANY({variantIds})
                    ORDER BY "Id"
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }

        // ==================================================
        // PRIVATE: DEDUCT STOCK
        // ==================================================

        private async Task DeductStockAsync(
            List<CartItem> items,
            CancellationToken cancellationToken)
        {
            var quantities = items
                .GroupBy(i => i.VariantId)
                .Select(g => new
                {
                    VariantId = g.Key,
                    Quantity = g.Sum(i => (long)i.Quantity)
                })
                .OrderBy(i => i.VariantId)
                .ToList();

            foreach (var item in quantities)
            {
                if (item.Quantity <= 0 ||
                    item.Quantity > int.MaxValue)
                {
                    throw new BadRequestException(
                        "Invalid checkout quantity.");
                }

                var quantity = (int)item.Quantity;

                var affectedRows = await _context.ProductVariants
                    .Where(v =>
                        v.Id == item.VariantId &&
                        v.Status == ProductVariantStatus.Active &&
                        v.StockQuantity >= quantity)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            v => v.StockQuantity,
                            v => v.StockQuantity - quantity),
                        cancellationToken);

                if (affectedRows != 1)
                {
                    throw new ConflictException(
                        $"Insufficient stock for variant {item.VariantId}.");
                }
            }
        }

        private static string GeneratePreviewHash(
            CheckoutPreviewResponse preview)
        {
            var content = new
            {
                preview.AddressId,
                preview.ReceiverName,
                preview.ReceiverPhone,
                preview.ShippingAddress,

                Shops = preview.Shops
                    .OrderBy(s => s.ShopId)
                    .Select(s => new
                    {
                        s.ShopId,
                        s.ShippingFee,

                        Items = s.Items
                            .OrderBy(i => i.CartItemId)
                            .Select(i => new
                            {
                                i.CartItemId,
                                i.ProductId,
                                i.VariantId,
                                i.ProductName,
                                i.Sku,
                                i.Size,
                                i.Color,
                                i.UnitPrice,
                                i.Quantity
                            })
                            .ToList()
                    })
                    .ToList()
            };

            var json = JsonSerializer.Serialize(content);

            var bytes = Encoding.UTF8.GetBytes(json);

            return Convert.ToHexString(
                SHA256.HashData(bytes));
        }
    }
}