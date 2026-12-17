using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;

namespace ecommerce_platform.Features.Reviews.Interfaces
{
    public interface IProductReviewService
    {
        Task<PagedResult<ReviewResponse>> GetReviewsAsync(
            long productId,
            ReviewQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<ReviewSummaryResponse> GetReviewSummaryAsync(
            long productId,
            CancellationToken cancellationToken = default);
    }
}