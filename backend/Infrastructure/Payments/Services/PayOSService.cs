using ecommerce_platform.Infrastructure.Payments.Interfaces;
using ecommerce_platform.Infrastructure.Payments.Models;
using PayOS;
using PayOS.Models;
using PayOS.Models.V2.PaymentRequests;
using PayOS.Models.Webhooks;

namespace ecommerce_platform.Infrastructure.Payments.Services
{
    public class PayOSService : IPayOSService
    {
        private readonly PayOSClient _payOSClient;

        public PayOSService(PayOSClient payOSClient)
        {
            _payOSClient = payOSClient;
        }

        public async Task<PayOSPaymentLinkResult> CreatePaymentLinkAsync(
            long orderCode,
            int amount,
            string description,
            string returnUrl,
            string cancelUrl)
        {
            var request = new CreatePaymentLinkRequest
            {
                OrderCode = orderCode,
                Amount = amount,
                Description = description,
                ReturnUrl = returnUrl,
                CancelUrl = cancelUrl
            };

            var response = await _payOSClient.PaymentRequests
                .CreateAsync(request);

            return new PayOSPaymentLinkResult
            {
                PaymentLinkId = response.PaymentLinkId,
                CheckoutUrl = response.CheckoutUrl
            };
        }

        public async Task<WebhookData> VerifyWebhookAsync(Webhook webhook)
        {
            return await _payOSClient.Webhooks.VerifyAsync(webhook);
        }

        public async Task<PaymentLink> GetPaymentLinkAsync(long orderCode)
        {
            return await _payOSClient.GetAsync<PaymentLink>(
                $"/v2/payment-requests/{orderCode}", new());
        }
    }
}