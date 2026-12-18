using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Models.Admin
{
    public class CreateAIModelRequest
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string ModelCode { get; set; } = string.Empty;
    }
}