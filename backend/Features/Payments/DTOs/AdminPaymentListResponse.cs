namespace ecommerce_platform.Features.Payments.DTOs.Admin
{
    public class AdminPaymentListResponse : PaymentListResponse
    {
        public string CustomerId { get; set; } = string.Empty;

        public string? CustomerFullName { get; set; }

        public string? CustomerEmail { get; set; }
    }
}