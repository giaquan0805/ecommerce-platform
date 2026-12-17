using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Orders.DTOs;

namespace ecommerce_platform.Features.Orders.Interfaces
{
    public interface ISellerOrderService
    {
        Task<PagedResult<OrderListResponse>> GetOrdersAsync(
            string userId,
            long shopId,
            OrderQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<OrderDetailResponse> GetOrderByIdAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default);

        Task ConfirmOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default);

        Task ShipOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default);

        Task DeliverOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancellationToken cancellationToken = default);

        Task CancelOrderAsync(
            string userId,
            long shopId,
            long orderId,
            CancelOrderRequest request,
            CancellationToken cancellationToken = default);
    }
}