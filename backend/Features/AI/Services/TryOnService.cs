using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Common.Validators;
using ecommerce_platform.Configurations;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.AI.DTOs;
using ecommerce_platform.Features.AI.Interfaces;
using ecommerce_platform.Infrastructure.AI.Interfaces;
using ecommerce_platform.Infrastructure.AI.Models;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Security.Cryptography;

namespace ecommerce_platform.Features.AI.Services
{
    public class TryOnService: ITryOnService
    {
        private readonly AppDbContext _context;
        private readonly IVirtualTryOnService _virtualTryOnService;
        private readonly IPrivateImageStorageService _privateStorage;
        private readonly IAIQuotaService _quotaService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OpenRouterOptions _openRouterOptions;
        private readonly CloudinarySettings _cloudinarySettings;
        private readonly ILogger<TryOnService> _logger;

        private const long MaxImageSize = 5 * 1024 * 1024;

        public TryOnService(
            AppDbContext context,
            IVirtualTryOnService virtualTryOnService,
            IPrivateImageStorageService privateStorage,
            IAIQuotaService quotaService,
            IHttpClientFactory httpClientFactory,
            IOptions<OpenRouterOptions> openRouterOptions,
            IOptions<CloudinarySettings> cloudinarySettings,
            ILogger<TryOnService> logger)
        {
            _context = context;
            _virtualTryOnService = virtualTryOnService;
            _privateStorage = privateStorage;
            _quotaService = quotaService;
            _httpClientFactory = httpClientFactory;
            _openRouterOptions = openRouterOptions.Value;
            _cloudinarySettings = cloudinarySettings.Value;
            _logger = logger;
        }

        private async Task ValidateRequestAsync(
            CreateTryOnRequest request,
            CancellationToken cancellationToken)
        {
            if (request.ProductId <= 0)
            {
                throw new BadRequestException("Invalid product ID.");
            }

            if (string.IsNullOrWhiteSpace(request.SelectedColor))
            {
                throw new BadRequestException("Selected color is required.");
            }

            if (!request.ConsentGiven)
            {
                throw new BadRequestException(
                    "Consent is required for AI virtual try-on.");
            }

            if (request.RequestKey == Guid.Empty)
            {
                throw new BadRequestException("Invalid request key.");
            }

            await ImageValidator.ValidateAsync(
                request.UserImage,
                MaxImageSize,
                cancellationToken);
        }

        private async Task<Product> GetProductAsync(
            long productId,
            CancellationToken cancellationToken)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Shop)
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p =>
                    p.Id == productId &&
                    p.Status == ProductStatus.Active &&
                    !p.IsBlockedByAdmin &&
                    p.Shop!.Status == ShopStatus.Active &&
                    p.Category!.IsActive &&
                    p.Variants.Any(v =>
                        v.Status == ProductVariantStatus.Active),
                    cancellationToken);

            if (product == null)
            {
                throw new NotFoundException("Product not found.");
            }

            if (!product.IsTryOnEnabled)
            {
                throw new BadRequestException(
                    "Virtual try-on is not enabled for this product.");
            }

            return product;
        }

        private async Task<ProductImage> GetGarmentImageAsync(
            long productId,
            string selectedColor,
            CancellationToken cancellationToken)
        {
            var color = selectedColor.Trim().ToUpperInvariant();

            var colorExists = await _context.ProductVariants
                .AnyAsync(v =>
                    v.ProductId == productId &&
                    v.Status == ProductVariantStatus.Active &&
                    v.Color.ToUpper() == color,
                    cancellationToken);

            if (!colorExists)
            {
                throw new BadRequestException("Selected color is not available.");
            }

            var image = await _context.ProductImages
                .AsNoTracking()
                .Where(i =>
                    i.ProductId == productId &&
                    i.ImageType == ProductImageType.TryOnFront &&
                    i.Color != null &&
                    i.Color.ToUpper() == color)
                .OrderBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (image == null)
            {
                throw new BadRequestException(
                    "No try-on image found for the selected color.");
            }

            return image;
        }

        private async Task<string> ConvertGarmentImageAsync(
            string imageUrl,
            CancellationToken cancellationToken)
        {
            if (!Uri.TryCreate(
                    imageUrl,
                    UriKind.Absolute,
                    out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.Host != "res.cloudinary.com" ||
                !uri.IsDefaultPort ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !uri.AbsolutePath.StartsWith(
                    $"/{_cloudinarySettings.CloudName}/image/upload/",
                    StringComparison.Ordinal))
            {
                throw new BadRequestException(
                    "Invalid garment image URL.");
            }

            using var timeoutCts =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));

            cancellationToken = timeoutCts.Token;

            var client = _httpClientFactory.CreateClient("TryOnImages");

            using var response = await client.GetAsync(
                uri,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new BadRequestException(
                    "Unable to load garment image.");
            }

            var contentType =
                response.Content.Headers.ContentType?.MediaType;

            if (contentType is not
                ("image/jpeg" or "image/png" or "image/webp"))
            {
                throw new BadRequestException(
                    "Unsupported garment image format.");
            }

            if (response.Content.Headers.ContentLength > MaxImageSize)
            {
                throw new BadRequestException(
                    "Garment image is too large.");
            }

            await using var stream =
                await response.Content.ReadAsStreamAsync(
                    cancellationToken);

            using var memoryStream = new MemoryStream();

            var buffer = new byte[8192];

            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(
                buffer.AsMemory(),
                cancellationToken)) > 0)
            {
                if (memoryStream.Length + bytesRead > MaxImageSize)
                {
                    throw new BadRequestException(
                        "Garment image is too large.");
                }

                await memoryStream.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    cancellationToken);
            }

            if (memoryStream.Length == 0)
            {
                throw new BadRequestException(
                    "Garment image is empty.");
            }

            var base64 = Convert.ToBase64String(
                memoryStream.ToArray());

            return $"data:{contentType};base64,{base64}";
        }

        private static async Task<string> ComputeImageHashAsync(
            IFormFile file,
            CancellationToken cancellationToken)
        {
            await using var stream = file.OpenReadStream();

            var hash = await SHA256.HashDataAsync(
                stream,
                cancellationToken);

            return Convert.ToHexString(hash);
        }

        private async Task<TryOnRequest?> GetExistingRequestAsync(
            string userId,
            CreateTryOnRequest request,
            string imageHash,
            CancellationToken cancellationToken)
        {
            var existing = await _context.TryOnRequests
                .AsNoTracking()
                .Include(t => t.Product)
                .Include(t => t.Shop)
                .FirstOrDefaultAsync(
                    t => t.RequestKey == request.RequestKey,
                    cancellationToken);

            if (existing == null)
            {
                return null;
            }

            if (existing.UserId != userId ||
                existing.ProductId != request.ProductId ||
                !string.Equals(
                    existing.SelectedColor,
                    request.SelectedColor.Trim(),
                    StringComparison.OrdinalIgnoreCase) ||
                existing.InputImageHash != imageHash)
            {
                throw new ConflictException(
                    "Request key has already been used.");
            }

            return existing;
        }

        private static TryOnResponse MapToResponse(
            TryOnRequest request)
        {
            var canAccessImages =
                request.ExpiresAt.HasValue &&
                request.ExpiresAt.Value > DateTime.UtcNow;

            return new TryOnResponse
            {
                Id = request.Id,
                RequestKey = request.RequestKey,

                ProductId = request.ProductId,
                ProductName = request.Product?.Name ?? string.Empty,

                ShopId = request.ShopId,
                ShopName = request.Shop?.Name ?? string.Empty,

                SelectedColor = request.SelectedColor,

                InputImageUrl = canAccessImages &&
                    !string.IsNullOrEmpty(request.InputImagePublicId)
                    ? $"/api/ai/try-on/{request.Id}/images/input"
                    : null,

                GarmentImageUrl = request.GarmentImageUrl,

                OutputImageUrl = canAccessImages &&
                    request.Status == TryOnRequestStatus.Succeeded &&
                    !string.IsNullOrEmpty(request.OutputImagePublicId)
                    ? $"/api/ai/try-on/{request.Id}/images/output"
                    : null,

                Status = request.Status.ToString(),
                QuotaStatus = request.QuotaStatus.ToString(),

                ErrorMessage = request.ErrorMessage,

                CreatedAt = request.CreatedAt,
                CompletedAt = request.CompletedAt,
                ExpiresAt = request.ExpiresAt
            };
        }

        private async Task TryDeletePrivateImageAsync(string publicId)
        {
            try
            {
                await _privateStorage.DeleteAsync(
                    publicId,
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to delete private image {PublicId}.",
                    publicId);
            }
        }

        private async Task<TryOnResponse> LoadTryOnResponseAsync(
            string userId,
            long id,
            CancellationToken cancellationToken)
        {
            var request = await _context.TryOnRequests
                .AsNoTracking()
                .Include(t => t.Product)
                .Include(t => t.Shop)
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.UserId == userId,
                    cancellationToken);

            if (request == null)
            {
                throw new NotFoundException(
                    "Try-on request not found.");
            }

            return MapToResponse(request);
        }

        public async Task<TryOnResponse> CreateTryOnAsync(
            string userId,
            CreateTryOnRequest request,
            CancellationToken cancellationToken = default)
        {
            // 1. Validate request
            await ValidateRequestAsync(
                request,
                cancellationToken);

            // 2. Check idempotency
            var imageHash = await ComputeImageHashAsync(
                request.UserImage,
                cancellationToken);

            var existing = await GetExistingRequestAsync(
                userId,
                request,
                imageHash,
                cancellationToken);

            if (existing != null)
            {
                return MapToResponse(existing);
            }

            // 3. Validate product and AI availability
            var product = await GetProductAsync(
                request.ProductId,
                cancellationToken);

            var garmentImage = await GetGarmentImageAsync(
                product.Id,
                request.SelectedColor,
                cancellationToken);

            var model = await GetAIModelAsync(
                cancellationToken);

            var usage = await GetAvailableUsageAsync(
                product.ShopId,
                cancellationToken);

            // 4. Prepare images
            var userImageDataUrl = await ConvertUserImageAsync(
                request.UserImage,
                cancellationToken);

            var garmentImageDataUrl = await ConvertGarmentImageAsync(
                garmentImage.ImageUrl,
                cancellationToken);

            // 5. Upload input image
            await using var inputStream =
                request.UserImage.OpenReadStream();

            var inputImage = await _privateStorage.UploadAsync(
                inputStream,
                request.UserImage.FileName,
                "ecommerce-platform/ai/try-on/inputs",
                cancellationToken);

            var now = DateTime.UtcNow;

            // 6. Prepare TryOnRequest entity
            var tryOnRequest = new TryOnRequest
            {
                UserId = userId,
                ShopId = product.ShopId,
                ProductId = product.Id,
                ProductImageId = garmentImage.Id,

                SelectedColor = garmentImage.Color!,

                AIModelId = model.Id,
                ShopAIUsageId = usage.Id,

                InputImageUrl = inputImage.Url,
                InputImagePublicId = inputImage.PublicId,
                InputImageHash = imageHash,

                GarmentImageUrl = garmentImage.ImageUrl,

                Status = TryOnRequestStatus.Processing,
                QuotaStatus = AIQuotaStatus.Reserved,

                ConsentGiven = true,
                ConsentAt = now,

                RequestKey = request.RequestKey,

                CreatedAt = now,
                ProcessingDeadline = now.AddMinutes(5),
                ExpiresAt = now.AddDays(7),

                RetryCount = 0
            };

            long tryOnRequestId;

            // 7. Reserve quota
            try
            {
                tryOnRequestId = await _quotaService.ReserveAsync(
                    tryOnRequest,
                    cancellationToken);
            }
            catch (ConflictException)
            {
                await TryDeletePrivateImageAsync(
                    inputImage.PublicId);

                existing = await GetExistingRequestAsync(
                    userId,
                    request,
                    imageHash,
                    CancellationToken.None);

                if (existing != null)
                {
                    return MapToResponse(existing);
                }

                throw;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation
                })
            {
                _context.Entry(tryOnRequest).State =
                    EntityState.Detached;

                await TryDeletePrivateImageAsync(
                    inputImage.PublicId);

                existing = await GetExistingRequestAsync(
                    userId,
                    request,
                    imageHash,
                    CancellationToken.None);

                if (existing != null)
                {
                    return MapToResponse(existing);
                }

                if (ex.InnerException is PostgresException postgresException &&
                    postgresException.ConstraintName ==
                        "UX_TryOnRequests_UserId_Processing")
                {
                    throw new ConflictException(
                        "You already have a try-on request in progress.");
                }

                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to confirm reservation for {RequestKey}.",
                    request.RequestKey);

                throw;
            }

            // 8. Execute AI request
            try
            {
                using var processingCts =
                    new CancellationTokenSource(
                        TimeSpan.FromMinutes(4));

                var processingToken = processingCts.Token;

                var result = await _virtualTryOnService
                    .GenerateTryOnAsync(
                        userImageDataUrl,
                        garmentImageDataUrl,
                        product.Name,
                        product.Category!.Name,
                        processingToken);

                // 9. Handle AI result
                switch (result.Outcome)
                {
                    case VirtualTryOnOutcome.Succeeded:

                        if (result.ImageBytes == null ||
                            result.ImageBytes.Length == 0 ||
                            result.ImageBytes.LongLength > MaxImageSize ||
                            result.ImageExtension is not
                                (".png" or ".jpg" or ".jpeg" or ".webp"))
                        {
                            await _quotaService.MarkTimedOutAsync(
                                tryOnRequestId,
                                "AI returned an invalid or oversized image.",
                                CancellationToken.None);

                            break;
                        }

                        using (var outputStream =
                            new MemoryStream(result.ImageBytes))
                        {
                            var outputImage =
                                await _privateStorage.UploadAsync(
                                    outputStream,
                                    $"result{result.ImageExtension}",
                                    "ecommerce-platform/ai/try-on/outputs",
                                    processingToken);

                            try
                            {
                                await _quotaService.ConsumeAsync(
                                    tryOnRequestId,
                                    outputImage.Url,
                                    outputImage.PublicId,
                                    CancellationToken.None);
                            }
                            catch (ConflictException)
                            {
                                await TryDeletePrivateImageAsync(
                                    outputImage.PublicId);

                                throw;
                            }
                        }

                        break;

                    case VirtualTryOnOutcome.Failed:

                        await _quotaService.RefundAsync(
                            tryOnRequestId,
                            "AI request failed.",
                            CancellationToken.None);

                        break;

                    default:

                        await _quotaService.MarkTimedOutAsync(
                            tryOnRequestId,
                            "Unable to confirm AI result.",
                            CancellationToken.None);

                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Try-on processing failed for request {RequestId}.",
                    tryOnRequestId);

                await TryMarkTimedOutAsync(tryOnRequestId);
            }

            // 10. Return final result
            return await LoadTryOnResponseAsync(
                userId,
                tryOnRequestId,
                CancellationToken.None);
        }

        private async Task TryMarkTimedOutAsync(long requestId)
        {
            try
            {
                await _quotaService.MarkTimedOutAsync(
                    requestId,
                    "Unable to complete try-on processing.",
                    CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unable to mark request {RequestId} as timed out.",
                    requestId);
            }
        }

        private async Task<AIModel> GetAIModelAsync(
            CancellationToken cancellationToken)
        {
            var model = await _context.AIModels
                .AsNoTracking()
                .FirstOrDefaultAsync(m =>
                    m.Provider == "OpenRouter" &&
                    m.ModelCode == _openRouterOptions.Model &&
                    m.IsActive,
                    cancellationToken);

            if (model == null)
            {
                throw new ConflictException(
                    "AI model is currently unavailable.");
            }

            return model;
        }

        private async Task<ShopAIUsage> GetAvailableUsageAsync(
            long shopId,
            CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;

            var usage = await _context.ShopAIUsages
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.Subscription!.ShopId == shopId &&
                    u.Subscription.Shop!.Status ==
                        ShopStatus.Active &&
                    u.Subscription.Status ==
                        ShopAISubscriptionStatus.Active &&
                    u.Subscription.StartDate <= now &&
                    u.Subscription.EndDate > now &&
                    u.Subscription.Payment != null &&
                    u.Subscription.Payment.Status ==
                        AIPackagePaymentStatus.Paid &&
                    (long)u.UsedCount + u.ReservedCount <
                        u.Subscription.TotalCredits,
                    cancellationToken);

            if (usage == null)
            {
                throw new ConflictException(
                    "Shop has no available AI credits.");
            }

            return usage;
        }

        private static async Task<string> ConvertUserImageAsync(
            IFormFile file,
            CancellationToken cancellationToken)
        {
            using var memoryStream = new MemoryStream();

            await file.CopyToAsync(memoryStream, cancellationToken);

            var base64 = Convert.ToBase64String(
                memoryStream.ToArray());

            return $"data:{file.ContentType};base64,{base64}";
        }

        public async Task<TryOnAvailabilityResponse> CheckAvailabilityAsync(
            long productId,
            string selectedColor,
            CancellationToken cancellationToken = default)
        {
            var response = new TryOnAvailabilityResponse
            {
                ProductId = productId,
                SelectedColor = selectedColor,
                IsAvailable = false
            };

            try
            {
                if (string.IsNullOrWhiteSpace(selectedColor))
                {
                    throw new BadRequestException(
                        "Selected color is required.");
                }

                var product = await GetProductAsync(
                    productId,
                    cancellationToken);

                await GetGarmentImageAsync(
                    productId,
                    selectedColor,
                    cancellationToken);

                await GetAIModelAsync(cancellationToken);

                await GetAvailableUsageAsync(
                    product.ShopId,
                    cancellationToken);

                response.IsAvailable = true;
            }
            catch (BadRequestException ex)
            {
                response.Reason = ex.Message;
            }
            catch (ConflictException ex)
            {
                response.Reason = ex.Message;
            }

            return response;
        }

        public async Task<PagedResult<TryOnHistoryResponse>> GetHistoryAsync(
            string userId,
            TryOnHistoryQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            var requests = _context.TryOnRequests
                .AsNoTracking()
                .Where(t => t.UserId == userId);

            var totalCount = await requests.CountAsync(
                cancellationToken);

            var offset = (long)(query.Page - 1) * query.PageSize;

            var result = new PagedResult<TryOnHistoryResponse>
            {
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };

            if (offset >= totalCount)
            {
                return result;
            }

            var items = await requests
                .Include(t => t.Product)
                .Include(t => t.Shop)
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Skip((int)offset)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var now = DateTime.UtcNow;

            result.Items = items.Select(t => new TryOnHistoryResponse
            {
                Id = t.Id,
                ProductId = t.ProductId,
                ProductName = t.Product?.Name ?? string.Empty,
                ShopName = t.Shop?.Name ?? string.Empty,
                SelectedColor = t.SelectedColor,
                GarmentImageUrl = t.GarmentImageUrl,

                OutputImageUrl =
                    t.Status == TryOnRequestStatus.Succeeded &&
                    t.ExpiresAt.HasValue &&
                    t.ExpiresAt.Value > now &&
                    !string.IsNullOrEmpty(t.OutputImagePublicId)
                        ? $"/api/ai/try-on/{t.Id}/images/output"
                        : null,

                Status = t.Status.ToString(),
                CreatedAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt
            }).ToList();

            return result;
        }

        public async Task<TryOnResponse> GetTryOnByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            return await LoadTryOnResponseAsync(
                userId,
                id,
                cancellationToken);
        }

        public async Task<TryOnImageResponse> GetImageAsync(
            string userId,
            long id,
            string imageType,
            CancellationToken cancellationToken = default)
        {
            if (imageType is not ("input" or "output"))
            {
                throw new BadRequestException("Invalid image type.");
            }

            var now = DateTime.UtcNow;

            var request = await _context.TryOnRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.Id == id &&
                    t.UserId == userId &&
                    t.ExpiresAt > now,
                    cancellationToken);

            if (request == null)
            {
                throw new NotFoundException("Image not found.");
            }

            if (imageType == "output" &&
                request.Status != TryOnRequestStatus.Succeeded)
            {
                throw new NotFoundException("Image not found.");
            }

            var publicId = imageType == "input"
                ? request.InputImagePublicId
                : request.OutputImagePublicId;

            if (string.IsNullOrWhiteSpace(publicId))
            {
                throw new NotFoundException("Image not found.");
            }

            var signedUrl = _privateStorage.GetSignedUrl(publicId);

            return await DownloadPrivateImageAsync(
                signedUrl,
                cancellationToken);
        }

        private async Task<TryOnImageResponse> DownloadPrivateImageAsync(
            string signedUrl,
            CancellationToken cancellationToken)
        {
            if (!Uri.TryCreate(signedUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                uri.Host != "res.cloudinary.com" ||
                !uri.IsDefaultPort ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !uri.AbsolutePath.StartsWith(
                    $"/{_cloudinarySettings.CloudName}/image/authenticated/",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Invalid private image URL.");
            }

            using var timeoutCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            timeoutCts.CancelAfter(TimeSpan.FromSeconds(30));

            var token = timeoutCts.Token;

            var client = _httpClientFactory.CreateClient("TryOnImages");

            using var response = await client.GetAsync(
                uri,
                HttpCompletionOption.ResponseHeadersRead,
                token);

            if (!response.IsSuccessStatusCode)
            {
                throw new NotFoundException("Unable to load image.");
            }

            var contentType =
                response.Content.Headers.ContentType?.MediaType;

            if (contentType is not
                ("image/jpeg" or "image/png" or "image/webp"))
            {
                throw new InvalidOperationException(
                    "Unsupported image format.");
            }

            if (response.Content.Headers.ContentLength > MaxImageSize)
            {
                throw new InvalidOperationException("Image is too large.");
            }

            await using var stream =
                await response.Content.ReadAsStreamAsync(token);

            using var memoryStream = new MemoryStream();

            var buffer = new byte[8192];

            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(
                buffer.AsMemory(), token)) > 0)
            {
                if (memoryStream.Length + bytesRead > MaxImageSize)
                {
                    throw new InvalidOperationException(
                        "Image is too large.");
                }

                await memoryStream.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    token);
            }

            if (memoryStream.Length == 0)
            {
                throw new NotFoundException("Image is empty.");
            }

            return new TryOnImageResponse
            {
                ImageBytes = memoryStream.ToArray(),
                ContentType = contentType
            };
        }
    }
}