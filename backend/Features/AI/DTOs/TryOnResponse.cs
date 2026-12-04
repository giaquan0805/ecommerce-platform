namespace ecommerce_platform.Features.AI.DTOs
{
    public class TryOnResponse
    {
        public long Id { get; set; }
        public Guid RequestKey { get; set; }

        public long ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;

        public long ShopId { get; set; }
        public string ShopName { get; set; } = string.Empty;

        public string SelectedColor { get; set; } = string.Empty;

        public string? InputImageUrl { get; set; }
        public string GarmentImageUrl { get; set; } = string.Empty;
        public string? OutputImageUrl { get; set; }

        public string Status { get; set; } = string.Empty;
        public string QuotaStatus { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}