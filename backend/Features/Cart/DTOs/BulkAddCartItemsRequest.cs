using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Cart.DTOs
{
    public class BulkAddCartItemsRequest
    {
        [Required]
        [MinLength(1)]
        [MaxLength(20)]
        public List<AddCartItemRequest> Items { get; set; } = [];
    }
}