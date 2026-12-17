namespace ecommerce_platform.Features.Orders.DTOs
{
    public class OrderDetailResponse : OrderListResponse
    {
        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string ShippingAddress { get; set; } = string.Empty;

        public DateTime? PaidAt { get; set; }

        public DateTime? CancelledAt { get; set; }

        public string? CancellationReason { get; set; }

        public List<OrderItemResponse> Items { get; set; } = [];

        public List<OrderStatusHistoryResponse> StatusHistories
        {
            get;
            set;
        } = [];
    }
}