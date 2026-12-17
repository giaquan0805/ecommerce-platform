namespace ecommerce_platform.Features.Payments.DTOs.Admin
{
    public class AdminPaymentDetailResponse : PaymentDetailResponse
    {
        public string CustomerId { get; set; } = string.Empty;

        public string? CustomerFullName { get; set; }

        public string? CustomerEmail { get; set; }
    }
}