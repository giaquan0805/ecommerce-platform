using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Payments.DTOs.Admin;

namespace ecommerce_platform.Features.Payments.Interfaces
{
    public interface IAdminPaymentService
    {
        Task<PagedResult<AdminPaymentListResponse>> GetPaymentsAsync(
            AdminPaymentQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<AdminPaymentDetailResponse> GetPaymentByIdAsync(
            long id,
            CancellationToken cancellationToken = default);
    }
}