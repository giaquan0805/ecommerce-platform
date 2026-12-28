using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.AI.DTOs.Subscriptions;
using ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace ecommerce_platform.Features.AI.Services
{
    internal static class AISubscriptionQueryHelper
    {
        public static IQueryable<ShopAISubscription> ApplyFilters(
            IQueryable<ShopAISubscription> subscriptions,
            AISubscriptionQueryParameters query,
            DateTime now)
        {
            ValidateQuery(query);

            if (query.Status.HasValue)
            {
                var status = query.Status.Value;

                subscriptions = status switch
                {
                    ShopAISubscriptionStatus.Active =>
                        subscriptions.Where(s =>
                            s.Status == ShopAISubscriptionStatus.Active &&
                            s.EndDate > now &&
                            (s.Usage == null ||
                             s.Usage.UsedCount < s.TotalCredits)),

                    ShopAISubscriptionStatus.Expired =>
                        subscriptions.Where(s =>
                            s.Status == ShopAISubscriptionStatus.Expired ||
                            (s.Status == ShopAISubscriptionStatus.Active &&
                             s.EndDate <= now)),

                    ShopAISubscriptionStatus.Exhausted =>
                        subscriptions.Where(s =>
                            s.Status == ShopAISubscriptionStatus.Exhausted ||
                            (s.Status == ShopAISubscriptionStatus.Active &&
                             s.EndDate > now &&
                             s.Usage != null &&
                             s.Usage.UsedCount >= s.TotalCredits)),

                    _ => subscriptions.Where(s => s.Status == status)
                };
            }

            if (query.PaymentStatus.HasValue)
            {
                subscriptions = subscriptions.Where(s =>
                    s.Payment != null &&
                    s.Payment.Status == query.PaymentStatus.Value);
            }

            if (query.AIPackageId.HasValue)
            {
                subscriptions = subscriptions.Where(s =>
                    s.AIPackageId == query.AIPackageId.Value);
            }

            if (query.FromDate.HasValue)
            {
                var fromDate = query.FromDate.Value.UtcDateTime;

                subscriptions = subscriptions.Where(s =>
                    s.CreatedAt >= fromDate);
            }

            if (query.ToDate.HasValue)
            {
                var toDate = query.ToDate.Value.UtcDateTime;

                subscriptions = subscriptions.Where(s =>
                    s.CreatedAt <= toDate);
            }

            return subscriptions;
        }

        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            IQueryable<ShopAISubscription> subscriptions,
            AISubscriptionQueryParameters query,
            Expression<Func<ShopAISubscription, T>> projection)
        {
            var totalCount = await subscriptions.CountAsync();

            var skip = ((long)query.Page - 1) * query.PageSize;

            var items = new List<T>();

            if (skip < totalCount)
            {
                items = await subscriptions
                    .OrderByDescending(s => s.CreatedAt)
                    .ThenByDescending(s => s.Id)
                    .Skip((int)skip)
                    .Take(query.PageSize)
                    .Select(projection)
                    .ToListAsync();
            }

            return new PagedResult<T>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public static Expression<
            Func<ShopAISubscription, AISubscriptionResponse>>
            CreateProjection(DateTime now)
        {
            return s => new AISubscriptionResponse
            {
                Id = s.Id,
                ShopId = s.ShopId,
                ShopName = s.Shop!.Name,
                AIPackageId = s.AIPackageId,
                PackageName = s.PackageName,
                Price = s.Price,
                TotalCredits = s.TotalCredits,
                DurationDays = s.DurationDays,

                Status =
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate <= now
                        ? ShopAISubscriptionStatus.Expired.ToString()
                        : s.Status == ShopAISubscriptionStatus.Active &&
                          s.Usage != null &&
                          s.Usage.UsedCount >= s.TotalCredits
                            ? ShopAISubscriptionStatus.Exhausted.ToString()
                            : s.Status.ToString(),

                UsedCount = s.Usage != null
                    ? s.Usage.UsedCount
                    : 0,

                ReservedCount = s.Usage != null
                    ? s.Usage.ReservedCount
                    : 0,

                AvailableCredits =
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate > now &&
                    s.Shop!.Status == ShopStatus.Active &&
                    s.Usage != null &&
                    s.Payment != null &&
                    s.Payment.Status == AIPackagePaymentStatus.Paid
                        ? (int)Math.Max(
                            0L,
                            (long)s.TotalCredits -
                            s.Usage.UsedCount -
                            s.Usage.ReservedCount)
                        : 0,

                StartDate = s.StartDate,
                EndDate = s.EndDate,
                CreatedAt = s.CreatedAt,

                Payment = s.Payment == null
                    ? null
                    : new AIPackagePaymentResponse
                    {
                        Id = s.Payment.Id,
                        Amount = s.Payment.Amount,
                        Status = s.Payment.Status.ToString(),

                        TransactionReference =
                            s.Payment.TransactionReference,

                        IsSimulated =
                            s.Payment.TransactionReference != null &&
                            s.Payment.TransactionReference
                                .StartsWith("SIM-AI-"),

                        PaidAt = s.Payment.PaidAt,
                        CreatedAt = s.Payment.CreatedAt,
                        Note = s.Payment.Note,

                        PaymentOrderCode = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => (long?)t.OrderCode)
                            .FirstOrDefault(),

                        CheckoutUrl = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => t.CheckoutUrl)
                            .FirstOrDefault(),

                        PaymentTransactionStatus = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => t.Status.ToString())
                            .FirstOrDefault(),
                    }
            };
        }

        private static void ValidateQuery(
            AISubscriptionQueryParameters query)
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
                    "Invalid subscription status.");
            }

            if (query.PaymentStatus.HasValue &&
                !Enum.IsDefined(query.PaymentStatus.Value))
            {
                throw new BadRequestException(
                    "Invalid payment status.");
            }

            if (query.AIPackageId.HasValue &&
                query.AIPackageId.Value <= 0)
            {
                throw new BadRequestException(
                    "Invalid AI package ID.");
            }

            if (query.FromDate.HasValue &&
                query.ToDate.HasValue &&
                query.FromDate.Value > query.ToDate.Value)
            {
                throw new BadRequestException(
                    "FromDate must not be greater than ToDate.");
            }
        }

        public static Expression<Func<ShopAISubscription, AdminAISubscriptionResponse>>
            CreateAdminProjection(DateTime now)
        {
            return s => new AdminAISubscriptionResponse
            {
                Id = s.Id,
                ShopId = s.ShopId,
                ShopName = s.Shop!.Name,
                AIPackageId = s.AIPackageId,
                PackageName = s.PackageName,
                Price = s.Price,
                TotalCredits = s.TotalCredits,
                DurationDays = s.DurationDays,

                Status =
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate <= now
                        ? ShopAISubscriptionStatus.Expired.ToString()
                        : s.Status == ShopAISubscriptionStatus.Active &&
                          s.Usage != null &&
                          s.Usage.UsedCount >= s.TotalCredits
                            ? ShopAISubscriptionStatus.Exhausted.ToString()
                            : s.Status.ToString(),

                UsedCount = s.Usage != null
                    ? s.Usage.UsedCount
                    : 0,

                ReservedCount = s.Usage != null
                    ? s.Usage.ReservedCount
                    : 0,

                AvailableCredits =
                    s.Status == ShopAISubscriptionStatus.Active &&
                    s.EndDate > now &&
                    s.Shop!.Status == ShopStatus.Active &&
                    s.Usage != null &&
                    s.Payment != null &&
                    s.Payment.Status == AIPackagePaymentStatus.Paid
                        ? (int)Math.Max(
                            0L,
                            (long)s.TotalCredits -
                            s.Usage.UsedCount -
                            s.Usage.ReservedCount)
                        : 0,

                StartDate = s.StartDate,
                EndDate = s.EndDate,
                CreatedAt = s.CreatedAt,

                OwnerId = s.Shop!.OwnerId,

                OwnerFullName = s.Shop.Owner != null
                    ? s.Shop.Owner.FullName
                    : null,

                OwnerEmail = s.Shop.Owner != null
                    ? s.Shop.Owner.Email
                    : null,

                ConfirmedByUserId = s.Payment != null
                    ? s.Payment.ConfirmedByUserId
                    : null,

                ConfirmedByFullName =
                    s.Payment != null &&
                    s.Payment.ConfirmedByUser != null
                        ? s.Payment.ConfirmedByUser.FullName
                        : null,

                Payment = s.Payment == null
                    ? null
                    : new AIPackagePaymentResponse
                    {
                        Id = s.Payment.Id,
                        Amount = s.Payment.Amount,
                        Status = s.Payment.Status.ToString(),

                        TransactionReference =
                            s.Payment.TransactionReference,

                        IsSimulated =
                            s.Payment.TransactionReference != null &&
                            s.Payment.TransactionReference
                                .StartsWith("SIM-AI-"),

                        PaidAt = s.Payment.PaidAt,
                        CreatedAt = s.Payment.CreatedAt,
                        Note = s.Payment.Note,

                        PaymentOrderCode = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => (long?)t.OrderCode)
                            .FirstOrDefault(),

                        CheckoutUrl = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => t.CheckoutUrl)
                            .FirstOrDefault(),

                        PaymentTransactionStatus = s.Payment.PaymentTransactions
                            .OrderByDescending(t => t.Id)
                            .Select(t => t.Status.ToString())
                            .FirstOrDefault(),
                    }
            };
        }
    }
}