using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Reviews.Services
{
    public class SellerReviewService : ISellerReviewService
    {
        private readonly AppDbContext _context;

        public SellerReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<SellerReviewResponse>> GetReviewsAsync(
            string userId,
            long shopId,
            SellerReviewQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            await EnsureShopOwnershipAsync(
                userId,
                shopId,
                cancellationToken);

            var reviews = _context.ProductReviews
                .AsNoTracking()
                .Where(x =>
                    x.OrderItem.Order.ShopId == shopId &&
                    x.OrderItem.Order.Shop.OwnerId == userId);

            reviews = ReviewQueryHelper.ApplyFilters(
                reviews,
                query);

            if (query.IsHidden.HasValue)
            {
                reviews = reviews.Where(
                    x => x.IsHidden == query.IsHidden.Value);
            }

            return await ReviewQueryHelper.ToPagedResultAsync(
                reviews,
                query,
                ReviewProjection,
                cancellationToken);
        }

        private async Task EnsureShopOwnershipAsync(
            string userId,
            long shopId,
            CancellationToken cancellationToken)
        {
            var exists = await _context.Shops
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == shopId &&
                    x.OwnerId == userId,
                    cancellationToken);

            if (!exists)
            {
                throw new NotFoundException(
                    "Shop not found.");
            }
        }

        private static readonly
            Expression<Func<ProductReview, SellerReviewResponse>>
            ReviewProjection = x => new SellerReviewResponse
            {
                Id = x.Id,
                ProductId = x.ProductId,

                CustomerName = x.User.FullName ?? string.Empty,
                CustomerAvatarUrl = x.User.AvatarUrl,

                OrderId = x.OrderItem.OrderId,
                OrderItemId = x.OrderItemId,

                ShopId = x.OrderItem.Order.ShopId,

                ProductName = x.OrderItem.ProductName,
                ProductImageUrl = x.OrderItem.ProductImageUrl,

                Size = x.OrderItem.Size,
                Color = x.OrderItem.Color,

                Rating = x.Rating,
                Comment = x.Comment,
                IsHidden = x.IsHidden,

                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            };
    }
}