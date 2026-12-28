using ecommerce_platform.Features.Checkout.DTOs;
using ecommerce_platform.Features.Checkout.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/checkout")]
    [Authorize]
    public class CheckoutController : ControllerBase
    {
        private readonly ICheckoutService _checkoutService;

        public CheckoutController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        [HttpPost("preview")]
        [ProducesResponseType(typeof(CheckoutPreviewResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Preview(
            [FromBody] CheckoutPreviewRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _checkoutService.PreviewAsync(
                userId,
                request,
                cancellationToken);

            return Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> CreateCheckout(
            [FromBody] CreateCheckoutRequest request,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _checkoutService.CreateCheckoutAsync(
                userId,
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetCheckoutById),
                new { id = result.Id },
                result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCheckoutById(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _checkoutService.GetCheckoutByIdAsync(
                userId,
                id,
                cancellationToken);

            return Ok(result);
        }

        [HttpPost("{id:long}/payment-link")]
        [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> CreatePaymentLink(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _checkoutService
                .CreatePaymentLinkAsync(
                    userId,
                    id,
                    cancellationToken);

            return Ok(result);
        }

        [HttpPost("{id:long}/cancel-payment")]
        [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> CancelPayment(
            long id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _checkoutService.CancelPaymentAsync(
                userId,
                id,
                cancellationToken);

            return Ok(result);
        }
    }
}