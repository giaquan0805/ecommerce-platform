using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Payments.DTOs.Admin;
using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Payments.Services
{
    public class AdminPaymentService : IAdminPaymentService
    {
        private readonly AppDbContext _context;

        public AdminPaymentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminPaymentListResponse>>
            GetPaymentsAsync(
                AdminPaymentQueryParameters query,
                CancellationToken cancellationToken = default)
        {
            var payments = _context.Payments
                .AsNoTracking()
                .AsQueryable();

            payments = PaymentQueryHelper.ApplyFilters(
                payments,
                query);

            if (query.ShopId.HasValue)
            {
                if (query.ShopId.Value <= 0)
                {
                    throw new BadRequestException(
                        "Invalid shop ID.");
                }

                payments = payments.Where(
                    x => x.Order.ShopId == query.ShopId.Value);
            }

            return await PaymentQueryHelper.ToPagedResultAsync(
                payments,
                query,
                ListProjection,
                cancellationToken);
        }

        public async Task<AdminPaymentDetailResponse>
            GetPaymentByIdAsync(
                long id,
                CancellationToken cancellationToken = default)
        {
            var payment = await _context.Payments
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(DetailProjection)
                .FirstOrDefaultAsync(cancellationToken);

            if (payment == null)
            {
                throw new NotFoundException(
                    "Payment not found.");
            }

            return payment;
        }

        private static readonly
            Expression<Func<Payment, AdminPaymentListResponse>>
            ListProjection = payment => new AdminPaymentListResponse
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

                CustomerId = payment.Order.Checkout.UserId,
                CustomerFullName =
                    payment.Order.Checkout.User.FullName,
                CustomerEmail =
                    payment.Order.Checkout.User.Email
            };

        private static readonly
            Expression<Func<Payment, AdminPaymentDetailResponse>>
            DetailProjection = payment => new AdminPaymentDetailResponse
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
                CancellationReason =
                    payment.Order.CancellationReason,

                CustomerId = payment.Order.Checkout.UserId,
                CustomerFullName =
                    payment.Order.Checkout.User.FullName,
                CustomerEmail =
                    payment.Order.Checkout.User.Email
            };
    }
}