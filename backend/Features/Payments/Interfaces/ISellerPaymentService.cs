using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Payments.DTOs;

namespace ecommerce_platform.Features.Payments.Interfaces
{
    public interface ISellerPaymentService
    {
        Task<PagedResult<PaymentListResponse>> GetPaymentsAsync(
            string userId,
            long shopId,
            PaymentQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<PaymentDetailResponse> GetPaymentByIdAsync(
            string userId,
            long shopId,
            long id,
            CancellationToken cancellationToken = default);
    }
}