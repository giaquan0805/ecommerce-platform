using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface ITryOnService
    {
        Task<TryOnResponse> CreateTryOnAsync(
            string userId,
            CreateTryOnRequest request,
            CancellationToken cancellationToken = default);

        Task<TryOnAvailabilityResponse> CheckAvailabilityAsync(
            long productId,
            string selectedColor,
            CancellationToken cancellationToken = default);

        Task<PagedResult<TryOnHistoryResponse>> GetHistoryAsync(
            string userId,
            TryOnHistoryQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<TryOnResponse> GetTryOnByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);

        Task<TryOnImageResponse> GetImageAsync(
            string userId,
            long id,
            string imageType,
            CancellationToken cancellationToken = default);
    }
}