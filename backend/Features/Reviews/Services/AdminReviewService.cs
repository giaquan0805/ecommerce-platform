using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Reviews.DTOs.Admin;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Reviews.Services
{
    public class AdminReviewService : IAdminReviewService
    {
        private readonly AppDbContext _context;

        public AdminReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminReviewResponse>> GetReviewsAsync(
            AdminReviewQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            var reviews = _context.ProductReviews
                .AsNoTracking()
                .AsQueryable();

            reviews = ReviewQueryHelper.ApplyFilters(
                reviews,
                query);

            if (query.ShopId.HasValue)
            {
                if (query.ShopId.Value <= 0)
                {
                    throw new BadRequestException(
                        "ShopId must be greater than 0.");
                }

                reviews = reviews.Where(
                    x => x.OrderItem.Order.ShopId ==
                         query.ShopId.Value);
            }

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

        public async Task HideReviewAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await ChangeReviewVisibilityAsync(
                id,
                true,
                cancellationToken);
        }

        public async Task UnhideReviewAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await ChangeReviewVisibilityAsync(
                id,
                false,
                cancellationToken);
        }

        private async Task ChangeReviewVisibilityAsync(
            long id,
            bool isHidden,
            CancellationToken cancellationToken)
        {
            var affectedRows = await _context.ProductReviews
                .Where(x => x.Id == id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.IsHidden, isHidden),
                    cancellationToken);

            if (affectedRows == 0)
            {
                throw new NotFoundException(
                    "Review not found.");
            }
        }

        private static readonly
            Expression<Func<ProductReview, AdminReviewResponse>>
            ReviewProjection = x => new AdminReviewResponse
            {
                Id = x.Id,
                ProductId = x.ProductId,

                CustomerId = x.UserId,
                CustomerName = x.User.FullName ?? string.Empty,
                CustomerEmail = x.User.Email,
                CustomerAvatarUrl = x.User.AvatarUrl,

                OrderId = x.OrderItem.OrderId,
                OrderItemId = x.OrderItemId,

                ShopId = x.OrderItem.Order.ShopId,
                ShopName = x.OrderItem.Order.Shop.Name,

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