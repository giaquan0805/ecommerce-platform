using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin
{
    public class AdminAISubscriptionQueryParameters
        : AISubscriptionQueryParameters
    {
        [Range(1, long.MaxValue)]
        public long? ShopId { get; set; }
    }
}