namespace ecommerce_platform.Features.Payments.DTOs
{
    public class PaymentDetailResponse : PaymentListResponse
    {
        public decimal Subtotal { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal OrderTotalAmount { get; set; }

        public DateTime OrderCreatedAt { get; set; }

        public DateTime? OrderCancelledAt { get; set; }

        public string? CancellationReason { get; set; }
    }
}