using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs.Subscriptions;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/seller/shops/{shopId:long}/ai/subscriptions")]
    [Authorize(Roles = "Seller")]
    public class SellerAISubscriptionsController : ControllerBase
    {
        private readonly ISellerAISubscriptionService
            _subscriptionService;

        public SellerAISubscriptionsController(
            ISellerAISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        [HttpPost]
        [ProducesResponseType(typeof(AISubscriptionResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateSubscription(
            long shopId,
            CreateAISubscriptionRequest request)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _subscriptionService
                .CreateSubscriptionAsync(userId, shopId, request);

            return CreatedAtAction(
                nameof(GetSubscriptionById),
                new
                {
                    shopId,
                    id = result.Id
                },
                result);
        }

        [HttpGet("current")]
        [ProducesResponseType(typeof(AISubscriptionResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCurrentSubscription(
            long shopId)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _subscriptionService
                .GetCurrentSubscriptionAsync(userId, shopId);

            return new JsonResult(result)
            {
                StatusCode = StatusCodes.Status200OK
            };
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AISubscriptionResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSubscriptions(
            long shopId,
            [FromQuery] AISubscriptionQueryParameters query)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _subscriptionService
                .GetSubscriptionsAsync(userId, shopId, query);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AISubscriptionResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSubscriptionById(
            long shopId,
            long id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _subscriptionService
                .GetSubscriptionByIdAsync(userId, shopId, id);

            return Ok(result);
        }

        [HttpPatch("{id:long}/cancel")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> CancelSubscription(
            long shopId,
            long id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            await _subscriptionService
                .CancelSubscriptionAsync(userId, shopId, id);

            return NoContent();
        }

        [HttpPost("{id:long}/payment-link")]
        [ProducesResponseType(typeof(AISubscriptionResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreatePaymentLink(
            long shopId,
            long id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _subscriptionService
                .CreatePaymentLinkAsync(userId, shopId, id);

            return Ok(result);
        }
    }
}