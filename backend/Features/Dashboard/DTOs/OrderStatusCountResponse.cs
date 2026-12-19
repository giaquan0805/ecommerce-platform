namespace ecommerce_platform.Features.Dashboard.DTOs
{
    public class OrderStatusCountResponse
    {
        public string Status { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}