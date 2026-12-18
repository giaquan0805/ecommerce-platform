using ecommerce_platform.Features.Products.DTOs;

namespace ecommerce_platform.Features.MixMatch.DTOs
{
    public class MixMatchProductResponse
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? PrimaryImageUrl { get; set; }

        public string? Gender { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public decimal MinPrice { get; set; }

        public decimal MaxPrice { get; set; }

        public string? RecommendedColor { get; set; }

        public int Score { get; set; }

        public List<ProductVariantResponse> Variants { get; set; } = [];
    }
}