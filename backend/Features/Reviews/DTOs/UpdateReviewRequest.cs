using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class UpdateReviewRequest
    {
        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(2000)]
        public string? Comment { get; set; }
    }
}