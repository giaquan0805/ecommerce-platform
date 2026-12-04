namespace ecommerce_platform.Features.AI.DTOs
{
    public class TryOnImageResponse
    {
        public byte[] ImageBytes { get; set; } = [];

        public string ContentType { get; set; } = string.Empty;
    }
}