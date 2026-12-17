namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class SellerReviewResponse : ReviewResponse
    {
        public long OrderId { get; set; }

        public long OrderItemId { get; set; }

        public long ShopId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string? ProductImageUrl { get; set; }

        public bool IsHidden { get; set; }
    }
}