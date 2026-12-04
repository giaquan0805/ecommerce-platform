using ecommerce_platform.Configurations;
using ecommerce_platform.Infrastructure.AI.Interfaces;
using ecommerce_platform.Infrastructure.AI.Models;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ecommerce_platform.Infrastructure.AI.Services
{
    public class OpenRouterAiService : IVirtualTryOnService
    {
        private readonly HttpClient _httpClient;
        private readonly OpenRouterOptions _options;
        private readonly ILogger<OpenRouterAiService> _logger;

        public OpenRouterAiService(
            HttpClient httpClient,
            IOptions<OpenRouterOptions> options,
            ILogger<OpenRouterAiService> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<VirtualTryOnResult> GenerateTryOnAsync(
            string userImageDataUrl,
            string productImageDataUrl,
            string productName,
            string categoryName,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(_options.ApiKey) ||
                string.IsNullOrWhiteSpace(_options.Endpoint) ||
                string.IsNullOrWhiteSpace(_options.Model))
            {
                _logger.LogError("OpenRouter configuration is missing.");

                return Failed("AI service is not configured.");
            }

            if (string.IsNullOrWhiteSpace(userImageDataUrl) ||
                string.IsNullOrWhiteSpace(productImageDataUrl))
            {
                return Failed("Invalid input images.");
            }

            var prompt = BuildPrompt(productName, categoryName);

            var requestBody = new
            {
                model = _options.Model,
                modalities = new[] { "image", "text" },
                messages = new[]
                {
                    new
                    {
                        role = "user",

                        content = new object[]
                        {
                            new
                            {
                                type = "text",
                                text = prompt
                            },
                            new
                            {
                                type = "image_url",
                                image_url = new
                                {
                                    url = userImageDataUrl
                                }
                            },
                            new
                            {
                                type = "image_url",
                                image_url = new
                                {
                                    url = productImageDataUrl
                                }
                            }
                        }
                    }
                }
            };

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _options.Endpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _options.ApiKey);

            request.Headers.TryAddWithoutValidation(
                "X-Title",
                "Ecommerce Platform - Virtual Try-On");

            request.Content = JsonContent.Create(requestBody);

            try
            {
                using var response = await _httpClient.SendAsync(
                    request,
                    cancellationToken);

                var responseContent =
                    await response.Content.ReadAsStringAsync(
                        cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var outcome = response.StatusCode switch
                    {
                        HttpStatusCode.BadRequest
                            => VirtualTryOnOutcome.Failed,

                        HttpStatusCode.Unauthorized
                            => VirtualTryOnOutcome.Failed,

                        HttpStatusCode.Forbidden
                            => VirtualTryOnOutcome.Failed,

                        HttpStatusCode.PaymentRequired
                            => VirtualTryOnOutcome.Failed,

                        HttpStatusCode.TooManyRequests
                            => VirtualTryOnOutcome.Failed,

                        HttpStatusCode.RequestTimeout
                            => VirtualTryOnOutcome.TimedOut,

                        HttpStatusCode.GatewayTimeout
                            => VirtualTryOnOutcome.TimedOut,

                        _ => VirtualTryOnOutcome.Unknown
                    };
                    _logger.LogWarning(
                        "OpenRouter request failed. StatusCode: {StatusCode}",
                        response.StatusCode);

                    return Failed("AI request failed.", outcome);
                }

                var imageDataUrl =
                    ExtractImageDataUrl(responseContent);

                if (string.IsNullOrWhiteSpace(imageDataUrl))
                {
                    _logger.LogWarning(
                        "OpenRouter did not return an image.");

                    return Failed("AI did not return a generated image.");
                }

                var parsedImage = ParseImageDataUrl(imageDataUrl);

                if (parsedImage.ImageBytes == null ||
                    parsedImage.ImageBytes.Length == 0)
                {
                    return Failed("Invalid generated image.");
                }

                return new VirtualTryOnResult
                {
                    Outcome = VirtualTryOnOutcome.Succeeded,
                    Message = "Virtual try-on completed successfully.",
                    ImageBytes = parsedImage.ImageBytes,
                    ImageExtension = parsedImage.Extension,
                    ModelName = _options.Model
                };
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                return Failed(
                    "AI request timed out.",
                    VirtualTryOnOutcome.TimedOut);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "OpenRouter request failed.");

                return Failed(
                    "Unable to connect to AI provider.",
                    VirtualTryOnOutcome.Unknown);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Invalid OpenRouter response.");

                return Failed(
                    "Invalid AI response.",
                    VirtualTryOnOutcome.Unknown);
            }
        }

        private static string BuildPrompt(
            string productName,
            string categoryName)
        {
            return $"""
                I have two images.

                The first image is a photo of a person.

                The second image shows a clothing product called
                "{productName}" in the category "{categoryName}".

                IMPORTANT INSTRUCTIONS:

                1. Identify only the main clothing item in the second image.
                2. Ignore accessories, hats, bags and background objects.
                3. Generate a new realistic photo of the person wearing
                   the main clothing item "{productName}".
                4. Keep the person's face, hair, body shape and pose
                   as close to the original as possible.
                5. Keep the rest of the outfit unchanged and replace only
                   the relevant clothing piece.
                6. Preserve natural lighting, folds, proportions and shadows.
                7. Output only the generated image, with no explanatory text.
                """;
        }

        private static string? ExtractImageDataUrl(
            string responseContent)
        {
            using var document = JsonDocument.Parse(responseContent);

            var root = document.RootElement;

            if (!root.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0)
            {
                return null;
            }

            var firstChoice = choices[0];

            if (!firstChoice.TryGetProperty("message", out var message))
            {
                return null;
            }

            if (message.TryGetProperty("images", out var images) &&
                images.ValueKind == JsonValueKind.Array)
            {
                foreach (var image in images.EnumerateArray())
                {
                    var imageUrl = GetImageUrlFromPart(image);

                    if (IsImageDataUrl(imageUrl))
                    {
                        return imageUrl;
                    }
                }
            }

            if (message.TryGetProperty("content", out var content) &&
                content.ValueKind == JsonValueKind.Array)
            {
                foreach (var part in content.EnumerateArray())
                {
                    var imageUrl = GetImageUrlFromPart(part);

                    if (IsImageDataUrl(imageUrl))
                    {
                        return imageUrl;
                    }
                }
            }

            return null;
        }

        private static string? GetImageUrlFromPart(JsonElement part)
        {
            if (part.ValueKind != JsonValueKind.Object ||
                !part.TryGetProperty("image_url", out var imageUrlElement))
            {
                return null;
            }

            if (imageUrlElement.ValueKind == JsonValueKind.String)
            {
                return imageUrlElement.GetString();
            }

            if (imageUrlElement.ValueKind == JsonValueKind.Object &&
                imageUrlElement.TryGetProperty("url", out var urlElement) &&
                urlElement.ValueKind == JsonValueKind.String)
            {
                return urlElement.GetString();
            }

            return null;
        }

        private static bool IsImageDataUrl(string? value)
        {
            return !string.IsNullOrWhiteSpace(value) &&
                   value.StartsWith(
                       "data:image/",
                       StringComparison.OrdinalIgnoreCase);
        }

        private static (byte[]? ImageBytes, string Extension)
            ParseImageDataUrl(string imageDataUrl)
        {
            var commaIndex = imageDataUrl.IndexOf(',');

            if (commaIndex <= 0)
            {
                return (null, ".png");
            }

            var header = imageDataUrl[..commaIndex];

            var base64Content = imageDataUrl[(commaIndex + 1)..];

            var extension = GetExtensionFromDataUrlHeader(header);

            try
            {
                var bytes = Convert.FromBase64String(base64Content);

                return (bytes, extension);
            }
            catch (FormatException)
            {
                return (null, extension);
            }
        }

        private static string GetExtensionFromDataUrlHeader(string header)
        {
            if (header.Contains(
                "image/jpeg",
                StringComparison.OrdinalIgnoreCase))
            {
                return ".jpg";
            }

            if (header.Contains(
                "image/webp",
                StringComparison.OrdinalIgnoreCase))
            {
                return ".webp";
            }

            return ".png";
        }

        private VirtualTryOnResult Failed(
            string message,
            VirtualTryOnOutcome outcome = VirtualTryOnOutcome.Unknown)
        {
            return new VirtualTryOnResult
            {
                Outcome = outcome,
                Message = message
            };
        }
    }
}