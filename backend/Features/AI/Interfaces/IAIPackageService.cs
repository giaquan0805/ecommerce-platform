using ecommerce_platform.Features.AI.DTOs.Packages;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface IAIPackageService
    {
        Task<List<AIPackageResponse>> GetPackagesAsync();

        Task<AIPackageResponse> GetPackageByIdAsync(long id);
    }
}   