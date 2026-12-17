using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Payments.DTOs;
using ecommerce_platform.Features.Payments.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Payments.Services
{
    public class SellerPaymentService : ISellerPaymentService
    {
        private readonly AppDbContext _context;

        public SellerPaymentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<PaymentListResponse>>
            GetPaymentsAsync(
                string userId,
                long shopId,
                PaymentQueryParameters query,
                CancellationToken cancellationToken = default)
        {
            await EnsureShopOwnershipAsync(
                userId,
                shopId,
                cancellationToken);

            var payments = GetOwnedPaymentsQuery(userId, shopId);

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
            long shopId,
            long id,
            CancellationToken cancellationToken = default)
        {
            var payment = await GetOwnedPaymentsQuery(userId, shopId)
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
            string userId,
            long shopId)
        {
            return _context.Payments
                .AsNoTracking()
                .Where(x =>
                    x.Order.ShopId == shopId &&
                    x.Order.Shop.OwnerId == userId);
        }

        private async Task EnsureShopOwnershipAsync(
            string userId,
            long shopId,
            CancellationToken cancellationToken)
        {
            var exists = await _context.Shops
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == shopId &&
                         x.OwnerId == userId,
                    cancellationToken);

            if (!exists)
            {
                throw new NotFoundException(
                    "Shop not found.");
            }
        }
    }
}