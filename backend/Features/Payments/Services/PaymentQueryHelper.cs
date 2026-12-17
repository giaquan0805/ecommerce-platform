using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Payments.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Payments.Services
{
    internal static class PaymentQueryHelper
    {
        public static IQueryable<Payment> ApplyFilters(
            IQueryable<Payment> payments,
            PaymentQueryParameters query)
        {
            ValidateQuery(query);

            if (query.Status.HasValue)
            {
                payments = payments.Where(
                    x => x.Status == query.Status.Value);
            }

            if (query.Method.HasValue)
            {
                payments = payments.Where(
                    x => x.Method == query.Method.Value);
            }

            if (query.FromDate.HasValue)
            {
                var fromDate = query.FromDate.Value.UtcDateTime;

                payments = payments.Where(
                    x => x.CreatedAt >= fromDate);
            }

            if (query.ToDate.HasValue)
            {
                var toDate = query.ToDate.Value.UtcDateTime;

                payments = payments.Where(
                    x => x.CreatedAt <= toDate);
            }

            return payments;
        }

        private static void ValidateQuery(
            PaymentQueryParameters query)
        {
            if (query.Page < 1 ||
                query.PageSize < 1 ||
                query.PageSize > 50)
            {
                throw new BadRequestException(
                    "Invalid pagination parameters.");
            }

            if (query.Status.HasValue &&
                !Enum.IsDefined(query.Status.Value))
            {
                throw new BadRequestException(
                    "Invalid payment status.");
            }

            if (query.Method.HasValue &&
                !Enum.IsDefined(query.Method.Value))
            {
                throw new BadRequestException(
                    "Invalid payment method.");
            }

            if (query.FromDate.HasValue &&
                query.ToDate.HasValue &&
                query.FromDate.Value > query.ToDate.Value)
            {
                throw new BadRequestException(
                    "FromDate must be less than or equal to ToDate.");
            }
        }

        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            IQueryable<Payment> payments,
            PaymentQueryParameters query,
            Expression<Func<Payment, T>> projection,
            CancellationToken cancellationToken = default)
        {
            var totalCount = await payments.CountAsync(
                cancellationToken);

            var skip = ((long)query.Page - 1) * query.PageSize;

            var items = new List<T>();

            if (skip < totalCount)
            {
                items = await payments
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Skip((int)skip)
                    .Take(query.PageSize)
                    .Select(projection)
                    .ToListAsync(cancellationToken);
            }

            return new PagedResult<T>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public static readonly
            Expression<Func<Payment, PaymentListResponse>>
            ListProjection = payment => new PaymentListResponse
            {
                Id = payment.Id,
                OrderId = payment.OrderId,
                CheckoutId = payment.Order.CheckoutId,
                ShopId = payment.Order.ShopId,
                ShopName = payment.Order.Shop.Name,
                ShopLogoUrl = payment.Order.Shop.LogoUrl,
                Method = payment.Method.ToString(),
                Amount = payment.Amount,
                Status = payment.Status.ToString(),
                OrderStatus = payment.Order.Status.ToString(),
                CreatedAt = payment.CreatedAt,
                PaidAt = payment.PaidAt
            };

        public static readonly
            Expression<Func<Payment, PaymentDetailResponse>>
            DetailProjection = payment => new PaymentDetailResponse
            {
                Id = payment.Id,
                OrderId = payment.OrderId,
                CheckoutId = payment.Order.CheckoutId,
                ShopId = payment.Order.ShopId,
                ShopName = payment.Order.Shop.Name,
                ShopLogoUrl = payment.Order.Shop.LogoUrl,
                Method = payment.Method.ToString(),
                Amount = payment.Amount,
                Status = payment.Status.ToString(),
                OrderStatus = payment.Order.Status.ToString(),
                CreatedAt = payment.CreatedAt,
                PaidAt = payment.PaidAt,

                Subtotal = payment.Order.Subtotal,
                ShippingFee = payment.Order.ShippingFee,
                OrderTotalAmount = payment.Order.TotalAmount,
                OrderCreatedAt = payment.Order.CreatedAt,
                OrderCancelledAt = payment.Order.CancelledAt,
                CancellationReason = payment.Order.CancellationReason
            };
    }
}