namespace ecommerce_platform.Infrastructure.Payments.Models
{
    public class PayOSPaymentLinkResult
    {
        public string PaymentLinkId { get; set; } = string.Empty;

        public string CheckoutUrl { get; set; } = string.Empty;
    }
}