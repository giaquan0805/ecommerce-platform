using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/ai/try-on")]
    [Authorize]
    public class TryOnController : ControllerBase
    {
        private readonly ITryOnService _tryOnService;

        public TryOnController(ITryOnService tryOnService)
        {
            _tryOnService = tryOnService;
        }

        [HttpPost]
        [EnableRateLimiting("TryOnPolicy")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [ProducesResponseType(typeof(TryOnResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreateTryOn(
            [FromForm] CreateTryOnRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _tryOnService.CreateTryOnAsync(
                userId,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("availability")]
        [ProducesResponseType(typeof(TryOnAvailabilityResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> CheckAvailability(
            [FromQuery] long productId,
            [FromQuery] string selectedColor,
            CancellationToken cancellationToken)
        {
            var result = await _tryOnService.CheckAvailabilityAsync(
                productId,
                selectedColor,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("history")]
        [ProducesResponseType(typeof(PagedResult<TryOnHistoryResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetHistory(
            [FromQuery] TryOnHistoryQueryParameters query,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _tryOnService.GetHistoryAsync(
                userId,
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(TryOnResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetTryOnById(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _tryOnService.GetTryOnByIdAsync(
                userId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}/images/{imageType}")]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp")]
        public async Task<IActionResult> GetImage(
            long id,
            string imageType,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _tryOnService.GetImageAsync(
                userId,
                id,
                imageType,
                cancellationToken);

            Response.Headers["X-Content-Type-Options"] = "nosniff";

            return File(
                result.ImageBytes,
                result.ContentType);
        }
    }
}