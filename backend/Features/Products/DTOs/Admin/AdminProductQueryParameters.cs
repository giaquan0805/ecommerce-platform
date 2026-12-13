using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Products.DTOs.Admin
{
    public class AdminProductQueryParameters
    {
        [MaxLength(200)]
        public string? Search { get; set; }

        [Range(1, long.MaxValue)]
        public long? ShopId { get; set; }

        [Range(1, long.MaxValue)]
        public long? CategoryId { get; set; }

        [EnumDataType(typeof(ProductStatus))]
        public ProductStatus? Status { get; set; }

        public bool? IsBlockedByAdmin { get; set; }

        public bool? IsTryOnEnabled { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}