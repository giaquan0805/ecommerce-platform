using ecommerce_platform.Features.Checkout.DTOs;

namespace ecommerce_platform.Features.Checkout.Interfaces
{
    public interface ICheckoutService
    {
        Task<CheckoutPreviewResponse> PreviewAsync(
            string userId,
            CheckoutPreviewRequest request,
            CancellationToken cancellationToken = default);

        Task<CheckoutResponse> CreateCheckoutAsync(
            string userId,
            CreateCheckoutRequest request,
            CancellationToken cancellationToken = default);

        Task<CheckoutResponse> GetCheckoutByIdAsync(
            string userId,
            long checkoutId,
            CancellationToken cancellationToken = default);

        Task<CheckoutResponse> CreatePaymentLinkAsync(
            string userId,
            long checkoutId,
            CancellationToken cancellationToken = default);

        Task<CheckoutResponse> CancelPaymentAsync(
            string userId,
            long checkoutId,
            CancellationToken cancellationToken = default);
    }
}