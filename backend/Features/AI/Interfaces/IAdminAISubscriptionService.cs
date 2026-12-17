using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs.Subscriptions.Admin;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface IAdminAISubscriptionService
    {
        Task<PagedResult<AdminAISubscriptionResponse>> GetSubscriptionsAsync(
            AdminAISubscriptionQueryParameters query);

        Task<AdminAISubscriptionResponse> GetSubscriptionByIdAsync(
            long id);

        Task ConfirmPaymentAsync(
            string adminId,
            long id);

        Task RejectPaymentAsync(
            string adminId,
            long id,
            RejectAIPackagePaymentRequest request);
    }
}