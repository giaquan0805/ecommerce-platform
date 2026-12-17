using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.AI.DTOs.Packages.Admin;

namespace ecommerce_platform.Features.AI.Interfaces
{
    public interface IAdminAIPackageService
    {
        Task<PagedResult<AdminAIPackageResponse>> GetPackagesAsync(
            AdminAIPackageQueryParameters query);

        Task<AdminAIPackageResponse> GetPackageByIdAsync(long id);

        Task<AdminAIPackageResponse> CreatePackageAsync(
            CreateAIPackageRequest request);

        Task<AdminAIPackageResponse> UpdatePackageAsync(
            long id,
            UpdateAIPackageRequest request);

        Task ActivatePackageAsync(long id);

        Task DeactivatePackageAsync(long id);
    }
}