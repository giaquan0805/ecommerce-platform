namespace ecommerce_platform.Configurations
{
    public class OpenRouterOptions
    {
        public const string SectionName = "OpenRouter";

        public string ApiKey { get; set; } = string.Empty;

        public string Endpoint { get; set; } = string.Empty;

        public string Model { get; set; } = string.Empty;
    }
}