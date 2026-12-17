using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Orders.DTOs
{
    public class CancelOrderRequest
    {
        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}