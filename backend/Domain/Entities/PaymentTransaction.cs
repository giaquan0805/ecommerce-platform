using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Domain.Entities
{
    public class PaymentTransaction
    {
        public long Id { get; set; }

        public long? CheckoutId { get; set; }

        public long? AIPackagePaymentId { get; set; }

        public PaymentProvider Provider { get; set; }
            = PaymentProvider.PayOS;

        public long OrderCode { get; set; }

        public string? PaymentLinkId { get; set; }

        public string? TransactionReference { get; set; }

        public string? CheckoutUrl { get; set; }

        public decimal Amount { get; set; }

        public PaymentTransactionStatus Status { get; set; }
            = PaymentTransactionStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? PaidAt { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public Checkout? Checkout { get; set; }

        public AIPackagePayment? AIPackagePayment { get; set; }
    }
}