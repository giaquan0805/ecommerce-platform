using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Orders.DTOs;

namespace ecommerce_platform.Features.Orders.Interfaces
{
    public interface ICustomerOrderService
    {
        Task<PagedResult<OrderListResponse>> GetOrdersAsync(
            string userId,
            OrderQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<OrderDetailResponse> GetOrderByIdAsync(
            string userId,
            long orderId,
            CancellationToken cancellationToken = default);

        Task CancelOrderAsync(
            string userId,
            long orderId,
            CancelOrderRequest request,
            CancellationToken cancellationToken = default);

        Task CompleteOrderAsync(
            string userId,
            long orderId,
            CancellationToken cancellationToken = default);
    }
}