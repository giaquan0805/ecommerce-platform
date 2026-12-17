using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Packages.Admin
{
    public class AdminAIPackageQueryParameters
    {
        [MaxLength(100)]
        public string? Search { get; set; }

        public bool? IsActive { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}