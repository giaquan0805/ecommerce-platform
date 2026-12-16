namespace ecommerce_platform.Features.Cart.DTOs
{
    public class CartItemResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public long VariantId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public string Size { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public int StockQuantity { get; set; }

        public decimal TotalPrice => UnitPrice * Quantity;

        public bool IsAvailable { get; set; }

        public string? UnavailableReason { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}