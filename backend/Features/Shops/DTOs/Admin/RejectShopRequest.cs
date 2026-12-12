using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Shops.DTOs.Admin
{
    public class RejectShopRequest
    {
        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}