using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs.Subscriptions;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface ISellerAISubscriptionService
    {
        Task<AISubscriptionResponse> CreateSubscriptionAsync(
            string userId,
            long shopId,
            CreateAISubscriptionRequest request);

        Task<AISubscriptionResponse?> GetCurrentSubscriptionAsync(
            string userId,
            long shopId);

        Task<PagedResult<AISubscriptionResponse>> GetSubscriptionsAsync(
            string userId,
            long shopId,
            AISubscriptionQueryParameters query);

        Task<AISubscriptionResponse> GetSubscriptionByIdAsync(
            string userId,
            long shopId,
            long id);

        Task CancelSubscriptionAsync(
            string userId,
            long shopId,
            long id);

        Task<AISubscriptionResponse> CreatePaymentLinkAsync(
            string userId,
            long shopId,
            long id);
    }
}