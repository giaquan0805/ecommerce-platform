namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class SellerProductImageResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public string? Color { get; set; }

        public string ImageUrl { get; set; } = string.Empty;

        public string ImageType { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }

        public int SortOrder { get; set; }

        public string? AltText { get; set; }
    }
}