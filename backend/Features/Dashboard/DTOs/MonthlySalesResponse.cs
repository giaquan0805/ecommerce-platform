namespace ecommerce_platform.Features.Dashboard.DTOs
{
    public class MonthlySalesResponse
    {
        public string Month { get; set; } = string.Empty;

        public decimal Amount { get; set; }
    }
}