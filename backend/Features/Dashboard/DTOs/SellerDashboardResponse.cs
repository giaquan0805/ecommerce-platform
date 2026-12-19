namespace ecommerce_platform.Features.Dashboard.DTOs
{
    public class SellerDashboardResponse
    {
        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public int TotalProducts { get; set; }

        public int ActiveProducts { get; set; }

        public int TotalOrders { get; set; }

        public int PendingOrders { get; set; }

        public int CompletedOrders { get; set; }

        public decimal TotalPaidOrderAmount { get; set; }

        public int TotalTryOnRequests { get; set; }

        public AIUsageSummaryResponse? AIUsage { get; set; }

        public List<MonthlySalesResponse> MonthlySales { get; set; } = [];

        public List<OrderStatusCountResponse> OrderStatuses { get; set; } = [];
    }
}