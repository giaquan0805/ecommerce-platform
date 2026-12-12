using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Shops.DTOs.Admin
{
    public class AdminShopQueryParameters
    {
        [MaxLength(200)]
        public string? Search { get; set; }

        [EnumDataType(typeof(ShopStatus))]
        public ShopStatus? Status { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}