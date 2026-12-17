namespace ecommerce_platform.Features.Orders.DTOs
{
    public class OrderListResponse
    {
        public long Id { get; set; }

        public long CheckoutId { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public string? ShopLogoUrl { get; set; }

        public decimal Subtotal { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public string PaymentStatus { get; set; } = string.Empty;

        public int TotalItems { get; set; }

        public long TotalQuantity { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}