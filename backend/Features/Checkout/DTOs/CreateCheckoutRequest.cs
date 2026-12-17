using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Checkout.DTOs
{
    public class CreateCheckoutRequest : CheckoutPreviewRequest
    {
        [Required]
        [EnumDataType(typeof(PaymentMethod))]
        public PaymentMethod? PaymentMethod { get; set; }

        public Guid IdempotencyKey { get; set; }

        [Required]
        [Range(typeof(decimal), "0", "9999999999999999.99")]
        public decimal? ExpectedTotalAmount { get; set; }

        [Required]
        [RegularExpression("^[A-Fa-f0-9]{64}$")]
        public string PreviewHash { get; set; } = string.Empty;
    }
}