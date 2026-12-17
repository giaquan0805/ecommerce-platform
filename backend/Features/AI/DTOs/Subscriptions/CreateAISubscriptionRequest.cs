using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Subscriptions
{
    public class CreateAISubscriptionRequest
    {
        [Range(1, long.MaxValue)]
        public long AIPackageId { get; set; }
    }
}