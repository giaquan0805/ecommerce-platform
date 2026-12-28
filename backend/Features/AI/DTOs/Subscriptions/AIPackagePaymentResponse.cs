namespace ecommerce_platform.Features.AI.DTOs.Subscriptions
{
    public class AIPackagePaymentResponse
    {
        public long Id { get; set; }

        public decimal Amount { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? TransactionReference { get; set; }

        public bool IsSimulated { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? Note { get; set; }

        public long? PaymentOrderCode { get; set; }

        public string? CheckoutUrl { get; set; }

        public string? PaymentTransactionStatus { get; set; }
    }
}