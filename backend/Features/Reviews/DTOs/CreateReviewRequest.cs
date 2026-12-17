using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class CreateReviewRequest
    {
        [Range(1, long.MaxValue)]
        public long OrderItemId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(2000)]
        public string? Comment { get; set; }
    }
}