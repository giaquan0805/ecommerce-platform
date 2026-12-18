namespace ecommerce_platform.Features.AI.DTOs.Models.Admin
{
    public class AdminAIModelResponse
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Provider { get; set; } = string.Empty;

        public string ModelCode { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public bool IsConfiguredForTryOn { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}