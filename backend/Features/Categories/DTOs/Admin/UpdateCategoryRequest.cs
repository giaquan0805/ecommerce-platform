using ecommerce_platform.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Categories.DTOs.Admin
{
    public class UpdateCategoryRequest
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Range(1, long.MaxValue)]
        public long? ParentId { get; set; }

        [EnumDataType(typeof(MixMatchGroup))]
        public MixMatchGroup? MixMatchGroup { get; set; }
    }
}