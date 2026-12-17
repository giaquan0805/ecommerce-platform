namespace ecommerce_platform.Features.AI.DTOs.Subscriptions
{
    public class AISubscriptionResponse
    {
        public long Id { get; set; }

        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public long AIPackageId { get; set; }

        public string PackageName { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int TotalCredits { get; set; }

        public int DurationDays { get; set; }

        public string Status { get; set; } = string.Empty;

        public int UsedCount { get; set; }

        public int ReservedCount { get; set; }

        public int AvailableCredits { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public DateTime CreatedAt { get; set; }

        public AIPackagePaymentResponse? Payment { get; set; }
    }
}