using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class ReviewQueryParameters
    {
        [Range(1, 5)]
        public int? Rating { get; set; }

        [Range(1, long.MaxValue)]
        public long? ProductId { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}