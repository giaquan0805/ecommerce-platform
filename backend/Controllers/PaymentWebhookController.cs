using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PayOS.Models;
using PayOS.Models.Webhooks;

namespace ecommerce_platform.Controllers
{
    [ApiController]
    [Route("api/payments/webhook")]
    public class PaymentWebhookController : ControllerBase
    {
        private readonly IPaymentWebhookService _webhookService;

        public PaymentWebhookController(
            IPaymentWebhookService webhookService)
        {
            _webhookService = webhookService;
        }

        [AllowAnonymous]
        [HttpPost("payos")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> HandlePayOSWebhook(
            [FromBody] Webhook webhook)
        {
            await _webhookService
                .HandlePayOSWebhookAsync(webhook);

            return Ok(new { success = true });
        }
    }
}