using ecommerce_platform.Data;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.AI.Services
{
    public class TryOnImageCleanupService
    {
        private readonly AppDbContext _context;
        private readonly IPrivateImageStorageService _privateStorage;
        private readonly ILogger<TryOnImageCleanupService> _logger;

        private const int CleanupBatchSize = 100;

        public TryOnImageCleanupService(
            AppDbContext context,
            IPrivateImageStorageService privateStorage,
            ILogger<TryOnImageCleanupService> logger)
        {
            _context = context;
            _privateStorage = privateStorage;
            _logger = logger;
        }

        public async Task<int> CleanupExpiredImagesAsync(
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var requests = await _context.TryOnRequests
                .AsNoTracking()
                .Where(t =>
                    t.ExpiresAt.HasValue &&
                    t.ExpiresAt.Value <= now &&
                    (t.QuotaStatus == AIQuotaStatus.Consumed ||
                     t.QuotaStatus == AIQuotaStatus.Refunded) &&
                    (t.InputImagePublicId != null ||
                     t.OutputImagePublicId != null))
                .OrderBy(t => t.ExpiresAt)
                .ThenBy(t => t.Id)
                .Select(t => new
                {
                    t.Id,
                    t.InputImagePublicId,
                    t.OutputImagePublicId
                })
                .Take(CleanupBatchSize)
                .ToListAsync(cancellationToken);

            var deletedCount = 0;

            foreach (var request in requests)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!string.IsNullOrWhiteSpace(
                    request.InputImagePublicId))
                {
                    if (await DeleteImageAsync(
                        request.Id,
                        request.InputImagePublicId,
                        true,
                        cancellationToken))
                    {
                        deletedCount++;
                    }
                }

                if (!string.IsNullOrWhiteSpace(
                    request.OutputImagePublicId))
                {
                    if (await DeleteImageAsync(
                        request.Id,
                        request.OutputImagePublicId,
                        false,
                        cancellationToken))
                    {
                        deletedCount++;
                    }
                }
            }

            return deletedCount;
        }

        private async Task<bool> DeleteImageAsync(
            long requestId,
            string publicId,
            bool isInputImage,
            CancellationToken cancellationToken)
        {
            try
            {
                // 1. Delete image from Cloudinary
                await _privateStorage.DeleteAsync(
                    publicId,
                    cancellationToken);

                // 2. Clear image information in database
                if (isInputImage)
                {
                    await _context.TryOnRequests
                        .Where(t =>
                            t.Id == requestId &&
                            t.InputImagePublicId == publicId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(
                                t => t.InputImagePublicId,
                                (string?)null)
                            .SetProperty(
                                t => t.InputImageUrl,
                                string.Empty),
                            cancellationToken);
                }
                else
                {
                    await _context.TryOnRequests
                        .Where(t =>
                            t.Id == requestId &&
                            t.OutputImagePublicId == publicId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(
                                t => t.OutputImagePublicId,
                                (string?)null)
                            .SetProperty(
                                t => t.OutputImageUrl,
                                (string?)null),
                            cancellationToken);
                }

                return true;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to delete expired image for try-on request {RequestId}.",
                    requestId);

                return false;
            }
        }
    }
}