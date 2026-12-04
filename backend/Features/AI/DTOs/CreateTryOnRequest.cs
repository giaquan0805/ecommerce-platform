using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs
{
    public class CreateTryOnRequest
    {
        [Range(1, long.MaxValue)]
        public long ProductId { get; set; }

        [Required]
        [StringLength(50)]
        public string SelectedColor { get; set; } = string.Empty;

        [Required]
        public IFormFile UserImage { get; set; } = null!;

        public bool ConsentGiven { get; set; }

        public Guid RequestKey { get; set; }
    }
}