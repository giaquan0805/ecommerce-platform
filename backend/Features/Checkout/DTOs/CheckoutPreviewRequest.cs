using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Checkout.DTOs
{
    public class CheckoutPreviewRequest
    {
        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public List<long> CartItemIds { get; set; } = [];

        [Range(1, long.MaxValue)]
        public long AddressId { get; set; }
    }
}