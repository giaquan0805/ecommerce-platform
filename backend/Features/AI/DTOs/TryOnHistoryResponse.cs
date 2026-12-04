namespace ecommerce_platform.Features.AI.DTOs
{
    public class TryOnHistoryResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        public string ShopName { get; set; } = string.Empty;

        public string SelectedColor { get; set; } = string.Empty;

        public string GarmentImageUrl { get; set; } = string.Empty;
        public string? OutputImageUrl { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}