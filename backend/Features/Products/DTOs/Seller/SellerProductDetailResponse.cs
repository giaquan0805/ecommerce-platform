namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class SellerProductDetailResponse
    {
        public long Id { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public long CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public bool IsCategoryActive { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Material { get; set; }

        public string? Gender { get; set; }

        public string Status { get; set; } = string.Empty;

        public bool IsBlockedByAdmin { get; set; }

        public string? BlockReason { get; set; }

        public DateTime? BlockedAt { get; set; }

        public bool IsTryOnEnabled { get; set; }

        public decimal? MinPrice { get; set; }

        public decimal? MaxPrice { get; set; }

        public long TotalStockQuantity { get; set; }

        public int VariantCount { get; set; }

        public int ActiveVariantCount { get; set; }

        public int ImageCount { get; set; }

        public string? PrimaryImageUrl { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}