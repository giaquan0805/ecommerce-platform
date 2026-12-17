using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Payments.DTOs;
using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Payments.Services
{
    public class CustomerPaymentService : ICustomerPaymentService
    {
        private readonly AppDbContext _context;

        public CustomerPaymentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<PaymentListResponse>>
            GetPaymentsAsync(
                string userId,
                PaymentQueryParameters query,
                CancellationToken cancellationToken = default)
        {
            var payments = GetOwnedPaymentsQuery(userId);

            payments = PaymentQueryHelper.ApplyFilters(
                payments,
                query);

            return await PaymentQueryHelper.ToPagedResultAsync(
                payments,
                query,
                PaymentQueryHelper.ListProjection,
                cancellationToken);
        }

        public async Task<PaymentDetailResponse> GetPaymentByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            var payment = await GetOwnedPaymentsQuery(userId)
                .Where(x => x.Id == id)
                .Select(PaymentQueryHelper.DetailProjection)
                .FirstOrDefaultAsync(cancellationToken);

            if (payment == null)
            {
                throw new NotFoundException(
                    "Payment not found.");
            }

            return payment;
        }

        private IQueryable<Payment> GetOwnedPaymentsQuery(
            string userId)
        {
            return _context.Payments
                .AsNoTracking()
                .Where(x => x.Order.Checkout.UserId == userId);
        }
    }
}