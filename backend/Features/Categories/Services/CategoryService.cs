using ecommerce_platform.Data;
using ecommerce_platform.Features.Categories.DTOs;
using ecommerce_platform.Features.Categories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Categories.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly AppDbContext _context;

        public CategoryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<CategoryResponse>> GetCategoriesAsync()
        {
            return await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new CategoryResponse
                {
                    Id = c.Id,
                    ParentId = c.ParentId,
                    Name = c.Name,
                    Slug = c.Slug,
                    MixMatchGroup = c.MixMatchGroup
                }).ToListAsync();
        }
    }
}