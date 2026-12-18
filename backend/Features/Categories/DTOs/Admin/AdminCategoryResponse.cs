using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Categories.DTOs.Admin
{
    public class AdminCategoryResponse
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public long? ParentId { get; set; }

        public string? ParentName { get; set; }

        public bool IsActive { get; set; }

        public int ChildrenCount { get; set; }

        public int ProductCount { get; set; }

        public MixMatchGroup MixMatchGroup { get; set; }
    }
}