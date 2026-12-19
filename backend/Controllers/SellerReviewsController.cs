using System.Security.Claims;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Reviews.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/reviews")]
    [Authorize(Roles = "Seller")]
    public class SellerReviewsController : ControllerBase
    {
        private readonly ISellerReviewService _reviewService;

        public SellerReviewsController(
            ISellerReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<SellerReviewResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<SellerReviewResponse>>> GetReviews(
            long shopId,
            [FromQuery] SellerReviewQueryParameters query,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _reviewService.GetReviewsAsync(
                userId,
                shopId,
                query,
                cancellationToken);

            return Ok(result);
        }
    }
}