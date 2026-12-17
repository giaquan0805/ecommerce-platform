namespace ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin
{
    public class AdminAISubscriptionResponse
        : AISubscriptionResponse
    {
        public string OwnerId { get; set; } = string.Empty;

        public string? OwnerFullName { get; set; }

        public string? OwnerEmail { get; set; }

        public string? ConfirmedByUserId { get; set; }

        public string? ConfirmedByFullName { get; set; }
    }
}