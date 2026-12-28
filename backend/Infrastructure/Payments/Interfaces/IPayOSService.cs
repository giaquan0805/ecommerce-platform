using ecommerce_platform.Infrastructure.Payments.Models;
using PayOS.Models;
using PayOS.Models.V2.PaymentRequests;
using PayOS.Models.Webhooks;

namespace ecommerce_platform.Infrastructure.Payments.Interfaces
{
    public interface IPayOSService
    {
        Task<PayOSPaymentLinkResult> CreatePaymentLinkAsync(
            long orderCode,
            int amount,
            string description,
            string returnUrl,
            string cancelUrl);

        Task<WebhookData> VerifyWebhookAsync(Webhook webhook);

        Task<PaymentLink> GetPaymentLinkAsync(long orderCode);
    }
}