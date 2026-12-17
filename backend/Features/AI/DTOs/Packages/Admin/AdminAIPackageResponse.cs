namespace ecommerce_platform.Features.AI.DTOs.Packages.Admin
{
    public class AdminAIPackageResponse : AIPackageResponse
    {
        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}