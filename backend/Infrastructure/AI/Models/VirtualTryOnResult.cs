namespace ecommerce_platform.Infrastructure.AI.Models
{
    public class VirtualTryOnResult
    {
        public VirtualTryOnOutcome Outcome { get; set; }
            = VirtualTryOnOutcome.Unknown;

        public bool Success =>
            Outcome == VirtualTryOnOutcome.Succeeded;

        public string Message { get; set; } = string.Empty;

        public byte[]? ImageBytes { get; set; }

        public string ImageExtension { get; set; } = ".png";

        public string ModelName { get; set; } = string.Empty;
    }
}