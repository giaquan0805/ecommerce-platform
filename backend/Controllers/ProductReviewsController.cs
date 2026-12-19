using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Reviews.Controllers
{
    [ApiController]
    [Route("api/products/{productId:long}/reviews")]
    [AllowAnonymous]
    public class ProductReviewsController : ControllerBase
    {
        private readonly IProductReviewService _reviewService;

        public ProductReviewsController(
            IProductReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<ReviewResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<ReviewResponse>>> GetReviews(
            long productId,
            [FromQuery] ReviewQueryParameters query,
            CancellationToken cancellationToken)
        {
            var result = await _reviewService.GetReviewsAsync(
                productId,
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("summary")]
        [ProducesResponseType(typeof(ReviewSummaryResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<ReviewSummaryResponse>> GetReviewSummary(
            long productId,
            CancellationToken cancellationToken)
        {
            var result = await _reviewService.GetReviewSummaryAsync(
                productId,
                cancellationToken);

            return Ok(result);
        }
    }
}