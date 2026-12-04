using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs
{
    public class ProductQueryParameters
    {
        [StringLength(200)]
        public string? Search { get; set; }

        [Range(1, long.MaxValue)]
        public long? CategoryId { get; set; }

        [Range(1, long.MaxValue)]
        public long? ShopId { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}