using ecommerce_platform.Domain.Entities;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface IAIQuotaService
    {
        Task<long> ReserveAsync(
            TryOnRequest request,
            CancellationToken cancellationToken = default);

        Task ConsumeAsync(
            long tryOnRequestId,
            string outputImageUrl,
            string outputImagePublicId,
            CancellationToken cancellationToken = default);

        Task RefundAsync(
            long tryOnRequestId,
            string errorMessage,
            CancellationToken cancellationToken = default);

        Task MarkTimedOutAsync(
            long tryOnRequestId,
            string errorMessage,
            CancellationToken cancellationToken = default);

        Task<int> RecoverExpiredRequestsAsync(
            CancellationToken cancellationToken = default);
    }
}