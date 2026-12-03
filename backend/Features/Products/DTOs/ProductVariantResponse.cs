namespace ecommerce_platform.Features.Products.DTOs
{
    public class ProductVariantResponse
    {
        public long Id { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
    }
}