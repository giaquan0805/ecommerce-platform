using ecommerce_platform.Features.MixMatch.DTOs;

namespace ecommerce_platform.Features.MixMatch.Interfaces
{
    public interface IMixMatchService
    {
        Task<MixMatchResponse> GetRecommendationsAsync(
            long productId,
            long? variantId);
    }
}