using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class CreateProductRequest
    {
        [Range(1, long.MaxValue)]
        public long CategoryId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(5000)]
        public string? Description { get; set; }

        [MaxLength(100)]
        public string? Material { get; set; }

        [MaxLength(30)]
        public string? Gender { get; set; }
    }
}