namespace ecommerce_platform.Features.Products.DTOs
{
    public class ProductDetailResponse
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }
        public string? Material { get; set; }
        public string? Gender { get; set; }

        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }

        public long ShopId { get; set; }
        public string ShopName { get; set; } = string.Empty;

        public long CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;

        public bool IsTryOnEnabled { get; set; }

        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }

        public List<ProductVariantResponse> Variants { get; set; } = [];
        public List<ProductImageResponse> Images { get; set; } = [];
    }
}