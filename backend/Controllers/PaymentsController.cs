using System.Security.Claims;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Payments.DTOs;
using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Payments.Controllers
{
    [ApiController]
    [Route("api/payments")]
    [Authorize(Roles = "Customer")]
    public class PaymentsController : ControllerBase
    {
        private readonly ICustomerPaymentService _paymentService;

        public PaymentsController(
            ICustomerPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<PaymentListResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<PaymentListResponse>>>
            GetPayments(
                [FromQuery] PaymentQueryParameters query,
                CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _paymentService.GetPaymentsAsync(
                userId,
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(PaymentDetailResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<PaymentDetailResponse>>
            GetPaymentById(
                long id,
                CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var result = await _paymentService.GetPaymentByIdAsync(
                userId,
                id,
                cancellationToken);

            return Ok(result);
        }
    }
}