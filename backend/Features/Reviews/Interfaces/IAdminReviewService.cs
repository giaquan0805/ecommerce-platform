using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs.Admin;

namespace ecommerce_platform.Features.Reviews.Interfaces
{
    public interface IAdminReviewService
    {
        Task<PagedResult<AdminReviewResponse>> GetReviewsAsync(
            AdminReviewQueryParameters query,
            CancellationToken cancellationToken = default);

        Task HideReviewAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task UnhideReviewAsync(
            long id,
            CancellationToken cancellationToken = default);
    }
}