using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs.Admin;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Reviews.Controllers
{
    [ApiController]
    [Route("api/admin/reviews")]
    [Authorize(Roles = "Admin")]
    public class AdminReviewsController : ControllerBase
    {
        private readonly IAdminReviewService _reviewService;

        public AdminReviewsController(
            IAdminReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<AdminReviewResponse>>> GetReviews(
            [FromQuery] AdminReviewQueryParameters query,
            CancellationToken cancellationToken)
        {
            var result = await _reviewService.GetReviewsAsync(
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpPatch("{id:long}/hide")]
        public async Task<IActionResult> HideReview(
            long id,
            CancellationToken cancellationToken)
        {
            await _reviewService.HideReviewAsync(
                id,
                cancellationToken);

            return NoContent();
        }

        [HttpPatch("{id:long}/unhide")]
        public async Task<IActionResult> UnhideReview(
            long id,
            CancellationToken cancellationToken)
        {
            await _reviewService.UnhideReviewAsync(
                id,
                cancellationToken);

            return NoContent();
        }
    }
}