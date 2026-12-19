using System.Security.Claims;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Reviews.Controllers
{
    [ApiController]
    [Route("api/reviews")]
    [Authorize(Roles = "Customer")]
    public class CustomerReviewsController : ControllerBase
    {
        private readonly ICustomerReviewService _reviewService;

        public CustomerReviewsController(
            ICustomerReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(CustomerReviewResponse), StatusCodes.Status201Created)]
        public async Task<ActionResult<CustomerReviewResponse>> CreateReview(
            [FromBody] CreateReviewRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _reviewService.CreateReviewAsync(
                userId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetReviewById),
                new { id = result.Id },
                result);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(typeof(CustomerReviewResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<CustomerReviewResponse>> UpdateReview(
            long id,
            [FromBody] UpdateReviewRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _reviewService.UpdateReviewAsync(
                userId,
                id,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("me")]
        [ProducesResponseType(typeof(PagedResult<CustomerReviewResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<CustomerReviewResponse>>> GetReviews(
            [FromQuery] ReviewQueryParameters query,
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
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("me/{id:long}")]
        [ProducesResponseType(typeof(CustomerReviewResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<CustomerReviewResponse>> GetReviewById(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _reviewService.GetReviewByIdAsync(
                userId,
                id,
                cancellationToken);

            return Ok(result);
        }
    }
}