using System.ComponentModel.DataAnnotations;
using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.Orders.DTOs
{
    public class OrderQueryParameters
    {
        [EnumDataType(typeof(OrderStatus))]
        public OrderStatus? Status { get; set; }

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 12;
    }
}