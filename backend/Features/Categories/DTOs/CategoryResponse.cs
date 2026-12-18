using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Categories.DTOs
{
    public class CategoryResponse
    {
        public long Id { get; set; }
        public long? ParentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public MixMatchGroup MixMatchGroup { get; set; }
    }
}