using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Reviews.DTOs;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Reviews.Services
{
    internal static class ReviewQueryHelper
    {
        public static IQueryable<ProductReview> ApplyFilters(
            IQueryable<ProductReview> reviews,
            ReviewQueryParameters query)
        {
            ValidateQuery(query);

            if (query.Rating.HasValue)
            {
                reviews = reviews.Where(
                    x => x.Rating == query.Rating.Value);
            }

            if (query.ProductId.HasValue)
            {
                reviews = reviews.Where(
                    x => x.ProductId == query.ProductId.Value);
            }

            return reviews;
        }

        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            IQueryable<ProductReview> reviews,
            ReviewQueryParameters query,
            Expression<Func<ProductReview, T>> projection,
            CancellationToken cancellationToken = default)
        {
            var totalCount = await reviews.CountAsync(cancellationToken);

            var skip = ((long)query.Page - 1) * query.PageSize;

            var items = new List<T>();

            if (skip < totalCount)
            {
                items = await reviews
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

        public static string MaskCustomerName(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return "Customer";
            }

            var name = fullName.Trim();

            return $"{name[0]}***";
        }

        private static void ValidateQuery(
            ReviewQueryParameters query)
        {
            if (query.Page < 1)
            {
                throw new BadRequestException(
                    "Page must be greater than or equal to 1.");
            }

            if (query.PageSize < 1 || query.PageSize > 50)
            {
                throw new BadRequestException(
                    "PageSize must be between 1 and 50.");
            }

            if (query.Rating.HasValue &&
                (query.Rating.Value < 1 || query.Rating.Value > 5))
            {
                throw new BadRequestException(
                    "Rating must be between 1 and 5.");
            }

            if (query.ProductId.HasValue &&
                query.ProductId.Value <= 0)
            {
                throw new BadRequestException(
                    "ProductId must be greater than 0.");
            }
        }
    }
}