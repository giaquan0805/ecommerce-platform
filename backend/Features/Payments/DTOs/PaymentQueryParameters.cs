using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Payments.DTOs
{
    public class PaymentQueryParameters
    {
        [EnumDataType(typeof(PaymentStatus))]
        public PaymentStatus? Status { get; set; }

        [EnumDataType(typeof(PaymentMethod))]
        public PaymentMethod? Method { get; set; }

        public DateTimeOffset? FromDate { get; set; }

        public DateTimeOffset? ToDate { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}