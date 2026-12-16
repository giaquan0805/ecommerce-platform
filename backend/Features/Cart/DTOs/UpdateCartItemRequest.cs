using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Cart.DTOs
{
    public class UpdateCartItemRequest
    {
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
    }
}