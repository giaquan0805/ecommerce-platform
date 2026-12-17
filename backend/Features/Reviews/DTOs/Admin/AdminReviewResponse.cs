namespace ecommerce_platform.Features.Reviews.DTOs.Admin
{
    public class AdminReviewResponse : SellerReviewResponse
    {
        public string CustomerId { get; set; } = string.Empty;

        public string? CustomerEmail { get; set; }

        public string ShopName { get; set; } = string.Empty;
    }
}