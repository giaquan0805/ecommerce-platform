using ecommerce_platform.Common.Models;
using ecommerce_platform.Features.Categories.DTOs.Admin;

namespace ecommerce_platform.Features.Categories.Interfaces
{
    public interface IAdminCategoryService
    {
        Task<PagedResult<AdminCategoryResponse>> GetCategoriesAsync(
            AdminCategoryQueryParameters query,
            CancellationToken cancellationToken = default);

        Task<AdminCategoryResponse> GetCategoryByIdAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task<AdminCategoryResponse> CreateCategoryAsync(
            CreateCategoryRequest request,
            CancellationToken cancellationToken = default);

        Task<AdminCategoryResponse> UpdateCategoryAsync(
            long id,
            UpdateCategoryRequest request,
            CancellationToken cancellationToken = default);

        Task ActivateCategoryAsync(
            long id,
            CancellationToken cancellationToken = default);

        Task DeactivateCategoryAsync(
            long id,
            CancellationToken cancellationToken = default);
    }
}