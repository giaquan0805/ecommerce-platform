using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Features.AI.DTOs.Packages;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.AI.Services
{
    public class AIPackageService : IAIPackageService
    {
        private readonly AppDbContext _context;

        public AIPackageService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<AIPackageResponse>> GetPackagesAsync()
        {
            return await _context.AIPackages
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Price)
                .ThenBy(p => p.Id)
                .Select(p => new AIPackageResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    TotalCredits = p.TotalCredits,
                    DurationDays = p.DurationDays
                })
                .ToListAsync();
        }

        public async Task<AIPackageResponse> GetPackageByIdAsync(long id)
        {
            var package = await _context.AIPackages
                .AsNoTracking()
                .Where(p => p.Id == id && p.IsActive)
                .Select(p => new AIPackageResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    TotalCredits = p.TotalCredits,
                    DurationDays = p.DurationDays
                })
                .FirstOrDefaultAsync();

            if (package == null)
            {
                throw new NotFoundException("AI package not found.");
            }

            return package;
        }
    }
}