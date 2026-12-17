using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.AI.DTOs.Subscriptions
{
    public class AISubscriptionQueryParameters
    {
        [EnumDataType(typeof(ShopAISubscriptionStatus))]
        public ShopAISubscriptionStatus? Status { get; set; }

        [EnumDataType(typeof(AIPackagePaymentStatus))]
        public AIPackagePaymentStatus? PaymentStatus { get; set; }

        [Range(1, long.MaxValue)]
        public long? AIPackageId { get; set; }

        public DateTimeOffset? FromDate { get; set; }

        public DateTimeOffset? ToDate { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}