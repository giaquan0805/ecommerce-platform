using ecommerce_platform.Features.Cart.DTOs;

namespace ecommerce_platform.Features.Cart.Interfaces
{
    public interface ICartService
    {
        Task<CartResponse> GetCartAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<CartResponse> AddItemAsync(
            string userId,
            AddCartItemRequest request,
            CancellationToken cancellationToken = default);

        Task<CartResponse> UpdateItemAsync(
            string userId,
            long cartItemId,
            UpdateCartItemRequest request,
            CancellationToken cancellationToken = default);

        Task RemoveItemAsync(
            string userId,
            long cartItemId,
            CancellationToken cancellationToken = default);

        Task ClearCartAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<CartResponse> BulkAddItemsAsync(
            string userId,
            BulkAddCartItemsRequest request,
            CancellationToken cancellationToken = default);
    }
}