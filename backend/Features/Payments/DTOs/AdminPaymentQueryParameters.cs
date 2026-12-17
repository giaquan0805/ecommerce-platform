using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Payments.DTOs.Admin
{
    public class AdminPaymentQueryParameters : PaymentQueryParameters
    {
        [Range(1, long.MaxValue)]
        public long? ShopId { get; set; }
    }
}