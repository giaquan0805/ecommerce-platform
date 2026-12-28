using PayOS.Models;
using PayOS.Models.Webhooks;

namespace ecommerce_platform.Features.Payments.Interfaces
{
    public interface IPaymentWebhookService
    {
        Task HandlePayOSWebhookAsync(Webhook webhook);
    }
}