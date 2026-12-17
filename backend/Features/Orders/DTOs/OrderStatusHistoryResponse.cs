namespace ecommerce_platform.Features.Orders.DTOs
{
    public class OrderStatusHistoryResponse
    {
        public long Id { get; set; }

        public string? OldStatus { get; set; }

        public string NewStatus { get; set; } = string.Empty;

        public DateTime ChangedAt { get; set; }

        public string? Note { get; set; }
    }
}   