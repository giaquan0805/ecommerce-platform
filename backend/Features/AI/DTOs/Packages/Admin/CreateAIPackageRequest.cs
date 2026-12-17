using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Packages.Admin
{
    public class CreateAIPackageRequest
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue)]
        public int TotalCredits { get; set; }

        [Range(1, 365)]
        public int DurationDays { get; set; } = 30;
    }
}