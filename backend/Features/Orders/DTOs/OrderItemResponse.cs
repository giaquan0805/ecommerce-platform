namespace ecommerce_platform.Features.Orders.DTOs
{
    public class OrderItemResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public long VariantId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string? ProductImageUrl { get; set; }

        public string Sku { get; set; } = string.Empty;

        public string Size { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public decimal TotalPrice { get; set; }

        public long? ReviewId { get; set; }

        public bool CanReview { get; set; }
    }
}