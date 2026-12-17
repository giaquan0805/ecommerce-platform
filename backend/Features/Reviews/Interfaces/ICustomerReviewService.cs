using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;

namespace ecommerce_platform.Features.Reviews.Interfaces
{
    public interface ICustomerReviewService
    {
        Task<CustomerReviewResponse> CreateReviewAsync(
            string userId,
            CreateReviewRequest request,
            CancellationToken cancellationToken = default);

        Task<CustomerReviewResponse> UpdateReviewAsync(
            string userId,
            long id,
            UpdateReviewRequest request,
            CancellationToken cancellationToken = default);

        Task<PagedResult<CustomerReviewResponse>> GetReviewsAsync(
            string userId,
            ReviewQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<CustomerReviewResponse> GetReviewByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);
    }
}