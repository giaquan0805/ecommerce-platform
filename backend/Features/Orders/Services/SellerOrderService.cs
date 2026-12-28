using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Orders.DTOs;
using ecommerce_platform.Features.Orders.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Orders.Services
{
    public class SellerOrderService : ISellerOrderService
    {
        private readonly AppDbContext _context;

        public SellerOrderService(AppDbContext context)
        {
            _context = context;
        }

        // ==================================================
        // GET ORDERS
        // ==================================================

        public async Task<PagedResult<OrderListResponse>> GetOrdersAsync(
            string userId,
            long shopId,
            OrderQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            await EnsureShopOwnershipAsync(
                userId,
                shopId,
                cancellationToken);

            if (query.Page <= 0 ||
                query.PageSize <= 0 ||
                query.PageSize > 50)
            {
                throw new BadRequestException(
                    "Invalid pagination parameters.");
            }

            var ordersQuery = _context.Orders
                .AsNoTracking()
                .Where(o =>
                    o.ShopId == shopId &&
                    o.Shop!.OwnerId == userId);

            if (query.Status.HasValue)
            {
                ordersQuery = ordersQuery.Where(
                    o => o.Status == query.Status.Value);
            }

            var totalCount = await ordersQuery.CountAsync(
                cancellationToken);

            var skip = (long)(query.Page - 1) * query.PageSize;

            if (skip >= totalCount)
            {
                return new PagedResult<OrderListResponse>
                {
                    Items = [],
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = totalCount
                };
            }

            var items = await ordersQuery
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id)
                .Skip((int)skip)
                .Take(query.PageSize)
                .Select(o => new OrderListResponse
                {
                    Id = o.Id,
                    CheckoutId = o.CheckoutId,

                    ShopId = o.ShopId,
                    ShopName = o.Shop!.Name,
                    ShopLogoUrl = o.Shop.LogoUrl,

                    Subtotal = o.Subtotal,
                    ShippingFee = o.ShippingFee,
                    TotalAmount = o.TotalAmount,

                    Status = o.Status.ToString(),

                    PaymentMethod =
                        o.Payment!.Method.ToString(),

                    PaymentStatus =
                        o.Payment.Status.ToString(),

                    TotalItems = o.Items.Count,

                    TotalQuantity = o.Items.Sum(
                        i => (long)i.Quantity),

                    CreatedAt = o.CreatedAt,
                    UpdatedAt = o.UpdatedAt
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<OrderListResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        // ==================================================
        // GET ORDER BY ID
        // ==================================================

        public async Task<OrderDetailResponse> GetOrderByIdAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Checkout)
                .Include(o => o.Shop)
                .Include(o => o.Payment)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Variant)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Review)
                .Include(o => o.StatusHistories)
                .AsSingleQuery()
                .FirstOrDefaultAsync(
                    o => o.Id == orderId &&
                         o.ShopId == shopId &&
                         o.Shop!.OwnerId == userId,
                    cancellationToken);

            if (order == null)
            {
                throw new NotFoundException(
                    "Order not found.");
            }

            return new OrderDetailResponse
            {
                Id = order.Id,
                CheckoutId = order.CheckoutId,

                ShopId = order.ShopId,
                ShopName = order.Shop!.Name,
                ShopLogoUrl = order.Shop.LogoUrl,

                Subtotal = order.Subtotal,
                ShippingFee = order.ShippingFee,
                TotalAmount = order.TotalAmount,

                Status = order.Status.ToString(),

                PaymentMethod =
                    order.Payment!.Method.ToString(),

                PaymentStatus =
                    order.Payment.Status.ToString(),

                TotalItems = order.Items.Count,

                TotalQuantity = order.Items.Sum(
                    i => (long)i.Quantity),

                ReceiverName = order.Checkout!.ReceiverName,
                ReceiverPhone = order.Checkout.ReceiverPhone,
                ShippingAddress = order.Checkout.ShippingAddress,

                PaidAt = order.Payment.PaidAt,

                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,

                CancelledAt = order.CancelledAt,
                CancellationReason = order.CancellationReason,

                Items = order.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemResponse
                    {
                        Id = i.Id,

                        ProductId = i.Variant!.ProductId,
                        VariantId = i.VariantId,

                        ProductName = i.ProductName,
                        ProductImageUrl = i.ProductImageUrl,

                        Sku = i.Sku,
                        Size = i.Size,
                        Color = i.Color,

                        UnitPrice = i.UnitPrice,
                        Quantity = i.Quantity,
                        TotalPrice = i.TotalPrice,

                        ReviewId = i.Review?.Id,
                        CanReview = false
                    })
                    .ToList(),

                StatusHistories = order.StatusHistories
                    .OrderBy(h => h.ChangedAt)
                    .ThenBy(h => h.Id)
                    .Select(h => new OrderStatusHistoryResponse
                    {
                        Id = h.Id,

                        OldStatus = h.OldStatus?.ToString(),
                        NewStatus = h.NewStatus.ToString(),

                        ChangedAt = h.ChangedAt,
                        Note = h.Note
                    })
                    .ToList()
            };
        }

        // ==================================================
        // CONFIRM ORDER
        // ==================================================

        public Task ConfirmOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default)
        {
            return ChangeOrderStatusAsync(
                userId,
                shopId,
                orderId,
                OrderStatus.Pending,
                OrderStatus.Confirmed,
                "Seller confirmed the order.",
                cancellationToken);
        }

        // ==================================================
        // SHIP ORDER
        // ==================================================

        public Task ShipOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default)
        {
            return ChangeOrderStatusAsync(
                userId,
                shopId,
                orderId,
                OrderStatus.Confirmed,
                OrderStatus.Shipping,
                "Seller started shipping the order.",
                cancellationToken);
        }

        // ==================================================
        // DELIVER ORDER
        // ==================================================

        public Task DeliverOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default)
        {
            return ChangeOrderStatusAsync(
                userId,
                shopId,
                orderId,
                OrderStatus.Shipping,
                OrderStatus.Delivered,
                "Seller confirmed successful delivery.",
                cancellationToken);
        }

        // ==================================================
        // CANCEL ORDER
        // ==================================================

        public async Task CancelOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancelOrderRequest request,
            CancellationToken cancellationToken = default)
        {
            var reason = request.Reason?.Trim();

            if (string.IsNullOrWhiteSpace(reason) ||
                reason.Length > 500)
            {
                throw new BadRequestException(
                    "A valid cancellation reason is required.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var order = await GetOwnedOrderForUpdateAsync(
                userId,
                shopId,
                orderId,
                cancellationToken);

            if (order.Status != OrderStatus.Pending &&
                order.Status != OrderStatus.Confirmed)
            {
                throw new BadRequestException(
                    "Only pending or confirmed orders can be cancelled.");
            }

            var payment = order.Payment;

            if (payment == null)
            {
                throw new ConflictException(
                    "Order payment was not found.");
            }

            if (payment.Method != PaymentMethod.COD)
            {
                throw new BadRequestException(
                    "This payment method is not currently supported.");
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                throw new ConflictException(
                    "Order payment cannot be cancelled.");
            }

            await _context.Entry(order)
                .Collection(o => o.Items)
                .LoadAsync(cancellationToken);

            // Hoàn trả tồn kho
            await RestoreStockAsync(
                order.Items,
                cancellationToken);

            var now = DateTime.UtcNow;

            var oldStatus = order.Status;

            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = now;
            order.CancellationReason = reason;
            order.UpdatedAt = now;

            payment.Status = PaymentStatus.Cancelled;
            payment.PaidAt = null;

            AddStatusHistory(
                order.Id,
                userId,
                oldStatus,
                OrderStatus.Cancelled,
                reason,
                now);

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }

        // ==================================================
        // PRIVATE: CHANGE ORDER STATUS
        // ==================================================

        private async Task ChangeOrderStatusAsync(
            string userId,
            long shopId,
            long orderId,
            OrderStatus expectedStatus,
            OrderStatus newStatus,
            string note,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockUserAsync(
                userId,
                cancellationToken);

            var order = await GetOwnedOrderForUpdateAsync(
                userId,
                shopId,
                orderId,
                cancellationToken);

            if (order.Status != expectedStatus)
            {
                throw new BadRequestException(
                    $"Cannot change order status from " +
                    $"{order.Status} to {newStatus}.");
            }

            var payment = order.Payment;

            if (payment == null)
            {
                throw new ConflictException(
                    "Order payment was not found.");
            }

            if (payment.Method == PaymentMethod.COD)
            {
                if (payment.Status != PaymentStatus.Pending)
                {
                    throw new ConflictException(
                        "Invalid COD payment status.");
                }
            }
            else if (payment.Method == PaymentMethod.PayOS)
            {
                if (payment.Status != PaymentStatus.Paid)
                {
                    throw new ConflictException(
                        "The order has not been paid.");
                }
            }
            else
            {
                throw new BadRequestException(
                    "Unsupported payment method.");
            }

            var now = DateTime.UtcNow;

            var oldStatus = order.Status;

            order.Status = newStatus;
            order.UpdatedAt = now;

            // Chỉ xác nhận thu tiền khi giao hàng COD
            if (newStatus == OrderStatus.Delivered &&
                payment.Method == PaymentMethod.COD)
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt = now;
            }

            AddStatusHistory(
                order.Id,
                userId,
                oldStatus,
                newStatus,
                note,
                now);

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }

        // ==================================================
        // PRIVATE: ENSURE SHOP OWNERSHIP
        // ==================================================

        private async Task EnsureShopOwnershipAsync(
            string userId,
            long shopId,
            CancellationToken cancellationToken)
        {
            var exists = await _context.Shops
                .AsNoTracking()
                .AnyAsync(
                    s => s.Id == shopId &&
                         s.OwnerId == userId,
                    cancellationToken);

            if (!exists)
            {
                throw new NotFoundException(
                    "Shop not found.");
            }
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
        // PRIVATE: GET OWNED ORDER FOR UPDATE
        // ==================================================

        private async Task<Order> GetOwnedOrderForUpdateAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken)
        {
            var orders = await _context.Orders
                .FromSqlInterpolated($"""
                    SELECT o.*
                    FROM "Orders" o
                    INNER JOIN "Shops" s
                        ON s."Id" = o."ShopId"
                    WHERE o."Id" = {orderId}
                      AND o."ShopId" = {shopId}
                      AND s."OwnerId" = {userId}
                    FOR UPDATE OF o
                    """)
                .AsTracking()
                .ToListAsync(cancellationToken);

            var order = orders.SingleOrDefault();

            if (order == null)
            {
                throw new NotFoundException(
                    "Order not found.");
            }

            await _context.Entry(order)
                .Reference(o => o.Payment)
                .LoadAsync(cancellationToken);

            return order;
        }

        // ==================================================
        // PRIVATE: ADD STATUS HISTORY
        // ==================================================

        private void AddStatusHistory(
            long orderId,
            string userId,
            OrderStatus oldStatus,
            OrderStatus newStatus,
            string note,
            DateTime changedAt)
        {
            _context.OrderStatusHistories.Add(
                new OrderStatusHistory
                {
                    OrderId = orderId,

                    OldStatus = oldStatus,
                    NewStatus = newStatus,

                    ChangedByUserId = userId,
                    ChangedAt = changedAt,

                    Note = note
                });
        }

        // ==================================================
        // PRIVATE: RESTORE STOCK
        // ==================================================

        private async Task RestoreStockAsync(
            ICollection<OrderItem> items,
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
                    throw new ConflictException(
                        "Invalid order item quantity.");
                }

                var quantity = (int)item.Quantity;

                var affectedRows = await _context.ProductVariants
                    .Where(v =>
                        v.Id == item.VariantId &&
                        v.StockQuantity <= int.MaxValue - quantity)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            v => v.StockQuantity,
                            v => v.StockQuantity + quantity),
                        cancellationToken);

                if (affectedRows != 1)
                {
                    throw new ConflictException(
                        $"Unable to restore stock for variant " +
                        $"{item.VariantId}.");
                }
            }
        }
    }
}