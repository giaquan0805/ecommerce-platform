using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs.Admin
{
    public class BlockProductRequest
    {
        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}