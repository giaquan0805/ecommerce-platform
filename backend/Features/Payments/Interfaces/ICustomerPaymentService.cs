using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Payments.DTOs;

namespace ecommerce_platform.Features.Payments.Interfaces
{
    public interface ICustomerPaymentService
    {
        Task<PagedResult<PaymentListResponse>> GetPaymentsAsync(
            string userId,
            PaymentQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<PaymentDetailResponse> GetPaymentByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);
    }
}