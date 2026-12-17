namespace ecommerce_platform.Features.AI.DTOs.Packages
{
    public class AIPackageResponse
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public int TotalCredits { get; set; }

        public int DurationDays { get; set; }
    }
}