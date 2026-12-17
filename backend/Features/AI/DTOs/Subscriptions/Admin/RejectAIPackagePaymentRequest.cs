using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin
{
    public class RejectAIPackagePaymentRequest
    {
        [Required]
        [MaxLength(1000)]
        public string Reason { get; set; } = string.Empty;
    }
}