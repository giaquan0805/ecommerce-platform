using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ecommerce_platform.Features.Reviews.Services
{
    public class CustomerReviewService : ICustomerReviewService
    {
        private readonly AppDbContext _context;

        public CustomerReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<CustomerReviewResponse> CreateReviewAsync(
            string userId,
            CreateReviewRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateReview(request.Rating, request.Comment);

            if (request.OrderItemId <= 0)
            {
                throw new BadRequestException(
                    "Invalid OrderItemId.");
            }

            var orderItem = await _context.OrderItems
                .AsNoTracking()
                .Where(x =>
                    x.Id == request.OrderItemId &&
                    x.Order.Checkout.UserId == userId)
                .Select(x => new
                {
                    x.Id,
                    x.Variant.ProductId,
                    OrderStatus = x.Order.Status
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (orderItem == null)
            {
                throw new NotFoundException(
                    "Order item not found.");
            }

            if (orderItem.OrderStatus != OrderStatus.Completed)
            {
                throw new BadRequestException(
                    "Only completed orders can be reviewed.");
            }

            var reviewExists = await _context.ProductReviews
                .AnyAsync(
                    x => x.OrderItemId == orderItem.Id,
                    cancellationToken);

            if (reviewExists)
            {
                throw new ConflictException(
                    "This order item has already been reviewed.");
            }

            var review = new ProductReview
            {
                UserId = userId,
                ProductId = orderItem.ProductId,
                OrderItemId = orderItem.Id,
                Rating = request.Rating,
                Comment = NormalizeComment(request.Comment),
                IsHidden = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductReviews.Add(review);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pgEx &&
                      pgEx.SqlState == PostgresErrorCodes.UniqueViolation &&
                      pgEx.ConstraintName == "IX_ProductReviews_OrderItemId")
            {
                throw new ConflictException(
                    "This order item has already been reviewed.");
            }

            return await GetReviewByIdAsync(
                userId,
                review.Id,
                cancellationToken);
        }

        public async Task<CustomerReviewResponse> UpdateReviewAsync(
            string userId,
            long id,
            UpdateReviewRequest request,
            CancellationToken cancellationToken = default)
        {
            ValidateReview(request.Rating, request.Comment);

            var comment = NormalizeComment(request.Comment);
            var now = DateTime.UtcNow;

            var affectedRows = await _context.ProductReviews
                .Where(x =>
                    x.Id == id &&
                    x.UserId == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Rating, request.Rating)
                    .SetProperty(x => x.Comment, comment)
                    .SetProperty(x => x.UpdatedAt, now),
                    cancellationToken);

            if (affectedRows == 0)
            {
                throw new NotFoundException(
                    "Review not found.");
            }

            return await GetReviewByIdAsync(
                userId,
                id,
                cancellationToken);
        }

        public async Task<PagedResult<CustomerReviewResponse>> GetReviewsAsync(
            string userId,
            ReviewQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            var reviews = GetOwnedReviewsQuery(userId);

            reviews = ReviewQueryHelper.ApplyFilters(
                reviews,
                query);

            return await ReviewQueryHelper.ToPagedResultAsync(
                reviews,
                query,
                ReviewProjection,
                cancellationToken);
        }

        public async Task<CustomerReviewResponse> GetReviewByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            var review = await GetOwnedReviewsQuery(userId)
                .Where(x => x.Id == id)
                .Select(ReviewProjection)
                .FirstOrDefaultAsync(cancellationToken);

            if (review == null)
            {
                throw new NotFoundException(
                    "Review not found.");
            }

            return review;
        }

        private IQueryable<ProductReview> GetOwnedReviewsQuery(
            string userId)
        {
            return _context.ProductReviews
                .AsNoTracking()
                .Where(x => x.UserId == userId);
        }

        private static readonly
            Expression<Func<ProductReview, CustomerReviewResponse>>
            ReviewProjection = x => new CustomerReviewResponse
            {
                Id = x.Id,
                ProductId = x.ProductId,

                CustomerName = x.User.FullName ?? string.Empty,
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

        private static void ValidateReview(
            int rating,
            string? comment)
        {
            if (rating < 1 || rating > 5)
            {
                throw new BadRequestException(
                    "Rating must be between 1 and 5.");
            }

            if (comment != null && comment.Length > 2000)
            {
                throw new BadRequestException(
                    "Comment must not exceed 2000 characters.");
            }
        }

        private static string? NormalizeComment(string? comment)
        {
            return string.IsNullOrWhiteSpace(comment)
                ? null
                : comment.Trim();
        }
    }
}