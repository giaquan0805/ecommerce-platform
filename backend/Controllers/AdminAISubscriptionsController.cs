using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/admin/ai/subscriptions")]
    [Authorize(Roles = "Admin")]
    public class AdminAISubscriptionsController : ControllerBase
    {
        private readonly IAdminAISubscriptionService
            _subscriptionService;

        public AdminAISubscriptionsController(
            IAdminAISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AdminAISubscriptionResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSubscriptions(
            [FromQuery] AdminAISubscriptionQueryParameters query)
        {
            var result = await _subscriptionService
                .GetSubscriptionsAsync(query);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AdminAISubscriptionResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSubscriptionById(
            long id)
        {
            var result = await _subscriptionService
                .GetSubscriptionByIdAsync(id);

            return Ok(result);
        }

        [HttpPatch("{id:long}/confirm-payment")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ConfirmPayment(long id)
        {
            var adminId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(adminId))
            {
                return Unauthorized();
            }

            await _subscriptionService
                .ConfirmPaymentAsync(adminId, id);

            return NoContent();
        }

        [HttpPatch("{id:long}/reject-payment")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RejectPayment(
            long id,
            RejectAIPackagePaymentRequest request)
        {
            var adminId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(adminId))
            {
                return Unauthorized();
            }

            await _subscriptionService
                .RejectPaymentAsync(adminId, id, request);

            return NoContent();
        }
    }
}