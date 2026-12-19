namespace ecommerce_platform.Features.Dashboard.DTOs
{
    public class AdminDashboardResponse
    {
        public int TotalUsers { get; set; }

        public int TotalShops { get; set; }

        public int ActiveShops { get; set; }

        public int PendingShops { get; set; }

        public int TotalProducts { get; set; }

        public int TotalOrders { get; set; }

        public decimal TotalPaidOrderAmount { get; set; }

        public decimal TotalAIPackageRevenue { get; set; }

        public int TotalTryOnRequests { get; set; }

        public int SuccessfulTryOnRequests { get; set; }

        public List<MonthlySalesResponse> MonthlySales { get; set; } = [];

        public List<OrderStatusCountResponse> OrderStatuses { get; set; } = [];
    }
}