using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Shops.DTOs.Owner
{
    public class UpdateShopRequest
    {
        [Required]
        [MaxLength(180)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal DefaultShippingFee { get; set; }
    }
}