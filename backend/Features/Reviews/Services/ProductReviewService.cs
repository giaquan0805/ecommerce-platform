using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Reviews.DTOs;
using ecommerce_platform.Features.Reviews.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Reviews.Services
{
    public class ProductReviewService : IProductReviewService
    {
        private readonly AppDbContext _context;

        public ProductReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<ReviewResponse>> GetReviewsAsync(
            long productId,
            ReviewQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            if (query.ProductId.HasValue &&
                query.ProductId.Value != productId)
            {
                throw new BadRequestException(
                    "ProductId in query must match ProductId in route.");
            }

            await EnsureProductIsPublicAsync(
                productId,
                cancellationToken);

            var reviews = GetPublicReviewsQuery(productId);

            reviews = ReviewQueryHelper.ApplyFilters(reviews, query);

            var result = await ReviewQueryHelper.ToPagedResultAsync(
                reviews,
                query,
                x => new ReviewResponse
                {
                    Id = x.Id,
                    ProductId = x.ProductId,
                    CustomerName = x.User.FullName ?? string.Empty,
                    CustomerAvatarUrl = x.User.AvatarUrl,
                    Size = x.OrderItem.Size,
                    Color = x.OrderItem.Color,
                    Rating = x.Rating,
                    Comment = x.Comment,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                },
                cancellationToken);

            foreach (var item in result.Items)
            {
                item.CustomerName =
                    ReviewQueryHelper.MaskCustomerName(
                        item.CustomerName);
            }

            return result;
        }

        public async Task<ReviewSummaryResponse> GetReviewSummaryAsync(
            long productId,
            CancellationToken cancellationToken = default)
        {
            await EnsureProductIsPublicAsync(
                productId,
                cancellationToken);

            var reviews = GetPublicReviewsQuery(productId);

            var summary = await reviews
                .GroupBy(x => x.ProductId)
                .Select(group => new ReviewSummaryResponse
                {
                    ProductId = group.Key,

                    AverageRating = group.Average(
                        x => (double)x.Rating),

                    ReviewCount = group.Count(),

                    FiveStarCount = group.Count(
                        x => x.Rating == 5),

                    FourStarCount = group.Count(
                        x => x.Rating == 4),

                    ThreeStarCount = group.Count(
                        x => x.Rating == 3),

                    TwoStarCount = group.Count(
                        x => x.Rating == 2),

                    OneStarCount = group.Count(
                        x => x.Rating == 1)
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (summary == null)
            {
                return new ReviewSummaryResponse
                {
                    ProductId = productId
                };
            }

            summary.AverageRating = Math.Round(
                summary.AverageRating,
                1,
                MidpointRounding.AwayFromZero);

            return summary;
        }

        private IQueryable<ProductReview> GetPublicReviewsQuery(
            long productId)
        {
            return _context.ProductReviews
                .AsNoTracking()
                .Where(x =>
                    x.ProductId == productId &&
                    !x.IsHidden &&
                    x.Product.Status == ProductStatus.Active &&
                    !x.Product.IsBlockedByAdmin &&
                    x.Product.Shop.Status == ShopStatus.Active &&
                    x.Product.Category.IsActive &&
                    x.Product.Variants.Any(v =>
                        v.Status == ProductVariantStatus.Active));
        }

        private async Task EnsureProductIsPublicAsync(
            long productId,
            CancellationToken cancellationToken)
        {
            var exists = await _context.Products
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Id == productId &&
                    x.Status == ProductStatus.Active &&
                    !x.IsBlockedByAdmin &&
                    x.Shop.Status == ShopStatus.Active &&
                    x.Category.IsActive &&
                    x.Variants.Any(v =>
                        v.Status == ProductVariantStatus.Active),
                    cancellationToken);

            if (!exists)
            {
                throw new NotFoundException("Product not found.");
            }
        }
    }
}