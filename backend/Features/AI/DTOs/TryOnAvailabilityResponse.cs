namespace ecommerce_platform.Features.AI.DTOs
{
    public class TryOnAvailabilityResponse
    {
        public long ProductId { get; set; }

        public string SelectedColor { get; set; } = string.Empty;

        public bool IsAvailable { get; set; }

        public string? Reason { get; set; }
    }
}