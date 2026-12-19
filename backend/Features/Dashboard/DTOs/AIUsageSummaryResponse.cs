namespace ecommerce_platform.Features.Dashboard.DTOs
{
    public class AIUsageSummaryResponse
    {
        public long SubscriptionId { get; set; }

        public string PackageName { get; set; } = string.Empty;

        public int TotalCredits { get; set; }

        public int UsedCredits { get; set; }

        public int ReservedCredits { get; set; }

        public int RemainingCredits { get; set; }

        public DateTime? EndDate { get; set; }
    }
}