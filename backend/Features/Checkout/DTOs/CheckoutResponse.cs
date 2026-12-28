namespace ecommerce_platform.Features.Checkout.DTOs
{
    public class CheckoutResponse
    {
        public long Id { get; set; }

        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string ShippingAddress { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public long? PaymentOrderCode { get; set; }

        public string? CheckoutUrl { get; set; }

        public string? PaymentTransactionStatus { get; set; }

        public Guid IdempotencyKey { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<CheckoutOrderResponse> Orders { get; set; } = [];

        public int TotalOrders => Orders.Count;

        public decimal Subtotal =>
            Orders.Sum(o => o.Subtotal);

        public decimal TotalShippingFee =>
            Orders.Sum(o => o.ShippingFee);
    }
}