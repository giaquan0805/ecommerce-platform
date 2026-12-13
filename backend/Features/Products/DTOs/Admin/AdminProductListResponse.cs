namespace ecommerce_platform.Features.Products.DTOs.Admin
{
    public class AdminProductListResponse
    {
        public long Id { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public long CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? PrimaryImageUrl { get; set; }

        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        public long TotalStockQuantity { get; set; }

        public int VariantCount { get; set; }

        public int ActiveVariantCount { get; set; }

        public string Status { get; set; } = string.Empty;

        public bool IsBlockedByAdmin { get; set; }

        public bool IsTryOnEnabled { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}