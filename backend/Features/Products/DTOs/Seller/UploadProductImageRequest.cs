using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class UploadProductImageRequest
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        [Required]
        [EnumDataType(typeof(ProductImageType))]
        public ProductImageType? ImageType { get; set; }

        [MaxLength(50)]
        public string? Color { get; set; }

        public bool IsPrimary { get; set; } = false;

        [Range(0, int.MaxValue)]
        public int SortOrder { get; set; } = 0;

        [MaxLength(255)]
        public string? AltText { get; set; }
    }
}