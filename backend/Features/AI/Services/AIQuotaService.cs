using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.AI.Services
{
    public class AIQuotaService : IAIQuotaService
    {
        private readonly AppDbContext _context;

        public AIQuotaService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<long> ReserveAsync(
            TryOnRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var now = DateTime.UtcNow;

            var affectedRows = await _context.ShopAIUsages
                .Where(u =>
                    u.Id == request.ShopAIUsageId &&
                    u.Subscription!.ShopId == request.ShopId &&
                    u.Subscription.Status ==
                        ShopAISubscriptionStatus.Active &&
                    u.Subscription.StartDate <= now &&
                    u.Subscription.EndDate > now &&
                    u.UsedCount + u.ReservedCount <
                        u.Subscription.TotalCredits)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        u => u.ReservedCount,
                        u => u.ReservedCount + 1)
                    .SetProperty(
                        u => u.UpdatedAt,
                        now),
                    cancellationToken);

            if (affectedRows == 0)
            {
                throw new ConflictException(
                    "Shop has no available AI credits.");
            }

            request.Status = TryOnRequestStatus.Processing;
            request.QuotaStatus = AIQuotaStatus.Reserved;

            _context.TryOnRequests.Add(request);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            // Không giữ Entity đã track vì các phương thức
            // bên dưới sử dụng ExecuteUpdateAsync.
            _context.Entry(request).State = EntityState.Detached;

            return request.Id;
        }

        public async Task ConsumeAsync(
            long tryOnRequestId,
            string outputImageUrl,
            string outputImagePublicId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var request = await GetRequestAsync(
                tryOnRequestId,
                cancellationToken);

            if (request.QuotaStatus == AIQuotaStatus.Consumed)
            {
                return;
            }

            var now = DateTime.UtcNow;

            var updatedRequest = await GetProcessingRequestQuery(
                    tryOnRequestId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        t => t.Status,
                        TryOnRequestStatus.Succeeded)
                    .SetProperty(
                        t => t.QuotaStatus,
                        AIQuotaStatus.Consumed)
                    .SetProperty(
                        t => t.OutputImageUrl,
                        outputImageUrl)
                    .SetProperty(
                        t => t.OutputImagePublicId,
                        outputImagePublicId)
                    .SetProperty(
                        t => t.CompletedAt,
                        now),
                    cancellationToken);

            EnsureUpdated(updatedRequest);

            var updatedUsage = await _context.ShopAIUsages
                .Where(u =>
                    u.Id == request.ShopAIUsageId &&
                    u.ReservedCount > 0)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        u => u.ReservedCount,
                        u => u.ReservedCount - 1)
                    .SetProperty(
                        u => u.UsedCount,
                        u => u.UsedCount + 1)
                    .SetProperty(
                        u => u.UpdatedAt,
                        now),
                    cancellationToken);

            EnsureUpdated(updatedUsage);

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task RefundAsync(
            long tryOnRequestId,
            string errorMessage,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var request = await GetRequestAsync(
                tryOnRequestId,
                cancellationToken);

            if (request.QuotaStatus == AIQuotaStatus.Refunded)
            {
                return;
            }

            var now = DateTime.UtcNow;

            var updatedRequest = await GetProcessingRequestQuery(
                    tryOnRequestId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        t => t.Status,
                        TryOnRequestStatus.Failed)
                    .SetProperty(
                        t => t.QuotaStatus,
                        AIQuotaStatus.Refunded)
                    .SetProperty(
                        t => t.ErrorMessage,
                        errorMessage)
                    .SetProperty(
                        t => t.CompletedAt,
                        now),
                    cancellationToken);

            EnsureUpdated(updatedRequest);

            var updatedUsage = await _context.ShopAIUsages
                .Where(u =>
                    u.Id == request.ShopAIUsageId &&
                    u.ReservedCount > 0)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        u => u.ReservedCount,
                        u => u.ReservedCount - 1)
                    .SetProperty(
                        u => u.UpdatedAt,
                        now),
                    cancellationToken);

            EnsureUpdated(updatedUsage);

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task MarkTimedOutAsync(
            long tryOnRequestId,
            string errorMessage,
            CancellationToken cancellationToken = default)
        {
            var affectedRows = await GetProcessingRequestQuery(
                    tryOnRequestId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        t => t.Status,
                        TryOnRequestStatus.TimedOut)
                    .SetProperty(
                        t => t.ErrorMessage,
                        errorMessage),
                    cancellationToken);

            EnsureUpdated(affectedRows);
        }

        private async Task<TryOnRequest> GetRequestAsync(
            long id,
            CancellationToken cancellationToken)
        {
            var request = await _context.TryOnRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    t => t.Id == id,
                    cancellationToken);

            if (request == null)
            {
                throw new NotFoundException(
                    "Try-on request not found.");
            }

            return request;
        }

        private IQueryable<TryOnRequest> GetProcessingRequestQuery(
            long id)
        {
            return _context.TryOnRequests.Where(t =>
                t.Id == id &&
                t.Status == TryOnRequestStatus.Processing &&
                t.QuotaStatus == AIQuotaStatus.Reserved);
        }

        private static void EnsureUpdated(int affectedRows)
        {
            if (affectedRows != 1)
            {
                throw new ConflictException(
                    "Invalid AI quota state or concurrent update.");
            }
        }
    }
}