using ecommerce_platform.Features.Categories.DTOs;

namespace ecommerce_platform.Features.Categories.Interfaces
{
    public interface ICategoryService
    {
        Task<List<CategoryResponse>> GetCategoriesAsync();
    }
}