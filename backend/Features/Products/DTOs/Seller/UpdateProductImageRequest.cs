using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class UpdateProductImageRequest
    {
        [Required]
        [Range(0, int.MaxValue)]
        public int? SortOrder { get; set; }

        [MaxLength(255)]
        public string? AltText { get; set; }
    }
}