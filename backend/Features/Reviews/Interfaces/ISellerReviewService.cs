using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;

namespace ecommerce_platform.Features.Reviews.Interfaces
{
    public interface ISellerReviewService
    {
        Task<PagedResult<SellerReviewResponse>> GetReviewsAsync(
            string userId,
            long shopId,
            SellerReviewQueryParameters query,
            CancellationToken cancellationToken = default);
    }
}