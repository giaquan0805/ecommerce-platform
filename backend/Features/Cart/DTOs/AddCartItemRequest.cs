using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Cart.DTOs
{
    public class AddCartItemRequest
    {
        [Range(1, long.MaxValue)]
        public long VariantId { get; set; }

        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
    }
}