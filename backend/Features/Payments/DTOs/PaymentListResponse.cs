namespace ecommerce_platform.Features.Payments.DTOs
{
    public class PaymentListResponse
    {
        public long Id { get; set; }

        public long OrderId { get; set; }

        public long CheckoutId { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public string? ShopLogoUrl { get; set; }

        public string Method { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string Status { get; set; } = string.Empty;

        public string OrderStatus { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? PaidAt { get; set; }
    }
}