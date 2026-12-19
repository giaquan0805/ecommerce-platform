using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Payments.DTOs.Admin;
using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ecommerce_platform.Features.Payments.Controllers
{
    [ApiController]
    [Route("api/admin/payments")]
    [Authorize(Roles = "Admin")]
    public class AdminPaymentsController : ControllerBase
    {
        private readonly IAdminPaymentService _paymentService;

        public AdminPaymentsController(
            IAdminPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<AdminPaymentListResponse>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<AdminPaymentListResponse>>>
            GetPayments(
                [FromQuery] AdminPaymentQueryParameters query,
                CancellationToken cancellationToken)
        {
            var result = await _paymentService.GetPaymentsAsync(
                query,
                cancellationToken);

            return Ok(result);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(typeof(AdminPaymentDetailResponse), StatusCodes.Status200OK)]
        public async Task<ActionResult<AdminPaymentDetailResponse>>
            GetPaymentById(
                long id,
                CancellationToken cancellationToken)
        {
            var result = await _paymentService.GetPaymentByIdAsync(
                id,
                cancellationToken);

            return Ok(result);
        }
    }
}