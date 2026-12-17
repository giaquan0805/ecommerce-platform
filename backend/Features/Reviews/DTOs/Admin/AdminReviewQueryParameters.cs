using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Reviews.DTOs.Admin
{
    public class AdminReviewQueryParameters
        : SellerReviewQueryParameters
    {
        [Range(1, long.MaxValue)]
        public long? ShopId { get; set; }
    }
}