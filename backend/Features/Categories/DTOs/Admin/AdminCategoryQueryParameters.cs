using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Categories.DTOs.Admin
{
    public class AdminCategoryQueryParameters
    {
        [MaxLength(200)]
        public string? Search { get; set; }

        public bool? IsActive { get; set; }

        [Range(1, long.MaxValue)]
        public long? ParentId { get; set; }

        public bool RootOnly { get; set; } = false;

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}