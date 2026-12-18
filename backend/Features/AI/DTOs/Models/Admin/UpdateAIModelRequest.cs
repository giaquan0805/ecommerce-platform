using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Models.Admin
{
    public class UpdateAIModelRequest
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;
    }
}