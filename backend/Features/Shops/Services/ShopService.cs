using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Shops.DTOs;
using ecommerce_platform.Features.Shops.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Shops.Services
{
    public class ShopService : IShopService
    {
        private readonly AppDbContext _context;

        public ShopService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Shop> GetActiveShopsQuery()
        {
            return _context.Shops
                .AsNoTracking()
                .Where(s => s.Status == ShopStatus.Active);
        }

        public async Task<List<ShopListResponse>> GetShopsAsync()
        {
            return await GetActiveShopsQuery()
                .OrderBy(s => s.Name)
                .ThenBy(s => s.Id)
                .Select(s => new ShopListResponse
                {
                    Id = s.Id,
                    Name = s.Name,
                    Slug = s.Slug,
                    LogoUrl = s.LogoUrl,

                    ProductCount = s.Products.Count(p =>
                        p.Status == ProductStatus.Active &&
                        !p.IsBlockedByAdmin &&
                        p.Category!.IsActive &&
                        p.Variants.Any(v =>
                            v.Status == ProductVariantStatus.Active))
                })
                .ToListAsync();
        }

        public async Task<ShopDetailResponse> GetShopByIdAsync(long id)
        {
            var shop = await GetActiveShopsQuery()
                .Where(s => s.Id == id)
                .Select(s => new ShopDetailResponse
                {
                    Id = s.Id,
                    Name = s.Name,
                    Slug = s.Slug,
                    Description = s.Description,
                    LogoUrl = s.LogoUrl,
                    BannerUrl = s.BannerUrl,
                    DefaultShippingFee = s.DefaultShippingFee,
                    CreatedAt = s.CreatedAt,

                    ProductCount = s.Products.Count(p =>
                        p.Status == ProductStatus.Active &&
                        !p.IsBlockedByAdmin &&
                        p.Category!.IsActive &&
                        p.Variants.Any(v =>
                            v.Status == ProductVariantStatus.Active))
                })
                .FirstOrDefaultAsync();

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }
    }
}