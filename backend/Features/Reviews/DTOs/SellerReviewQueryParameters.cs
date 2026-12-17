namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class SellerReviewQueryParameters
        : ReviewQueryParameters
    {
        public bool? IsHidden { get; set; }
    }
}