using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Products.DTOs;
using ecommerce_platform.Features.Products.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Products.Services
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Product> GetActiveProductsQuery()
        {
            return _context.Products
                .AsNoTracking()
                .Where(p =>
                    p.Status == ProductStatus.Active &&
                    !p.IsBlockedByAdmin &&
                    p.Shop!.Status == ShopStatus.Active &&
                    p.Category!.IsActive &&
                    p.Variants.Any(v =>
                        v.Status == ProductVariantStatus.Active));
        }

        public async Task<PagedResult<ProductListResponse>> GetProductsAsync(
            ProductQueryParameters query)
        {
            if (query.Page < 1 || query.PageSize < 1 || query.PageSize > 50)
            {
                throw new BadRequestException("Invalid pagination parameters.");
            }

            var productsQuery = GetActiveProductsQuery();

            // Search
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();

                search = search
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");

                productsQuery = productsQuery.Where(p =>
                    EF.Functions.ILike(p.Name, $"%{search}%", "\\"));
            }

            // Filter by Category
            if (query.CategoryId.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.CategoryId == query.CategoryId.Value);
            }

            // Filter by Shop
            if (query.ShopId.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.ShopId == query.ShopId.Value);
            }

            // Count before pagination
            var totalCount = await productsQuery.CountAsync();

            var offset = ((long)query.Page - 1) * query.PageSize;

            if (offset >= totalCount)
            {
                return new PagedResult<ProductListResponse>
                {
                    Items = [],
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = totalCount
                };
            }

            // Pagination and projection
            var products = await productsQuery
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Skip((int)offset)
                .Take(query.PageSize)
                .Select(p => new ProductListResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,

                    PrimaryImageUrl = p.Images
                        .Where(i => i.ImageType == ProductImageType.Gallery)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.SortOrder)
                        .ThenBy(i => i.Id)
                        .Select(i => i.ImageUrl)
                        .FirstOrDefault(),

                    MinPrice = p.Variants
                        .Where(v => v.Status == ProductVariantStatus.Active)
                        .Min(v => v.Price),

                    MaxPrice = p.Variants
                        .Where(v => v.Status == ProductVariantStatus.Active)
                        .Max(v => v.Price),

                    ShopId = p.ShopId,
                    ShopName = p.Shop!.Name,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category!.Name,

                    IsTryOnEnabled = p.IsTryOnEnabled,

                    AverageRating = p.Reviews
                        .Where(r => !r.IsHidden)
                        .Average(r => (double?)r.Rating) ?? 0,

                    ReviewCount = p.Reviews
                        .Count(r => !r.IsHidden), 
                }).ToListAsync();

            foreach (var product in products)
            {
                product.AverageRating = Math.Round(
                    product.AverageRating,
                    1,
                    MidpointRounding.AwayFromZero);
            }

            return new PagedResult<ProductListResponse>
            {
                Items = products,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<ProductDetailResponse> GetProductByIdAsync(long id)
        {
            var product = await GetActiveProductsQuery()
                .Where(p => p.Id == id)
                .Select(p => new ProductDetailResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Slug = p.Slug,

                    Description = p.Description,
                    Material = p.Material,
                    Gender = p.Gender,

                    MinPrice = p.Variants
                        .Where(v => v.Status == ProductVariantStatus.Active)
                        .Min(v => v.Price),

                    MaxPrice = p.Variants
                        .Where(v => v.Status == ProductVariantStatus.Active)
                        .Max(v => v.Price),

                    ShopId = p.ShopId,
                    ShopName = p.Shop!.Name,

                    CategoryId = p.CategoryId,
                    CategoryName = p.Category!.Name,

                    IsTryOnEnabled = p.IsTryOnEnabled,

                    AverageRating = p.Reviews
                        .Where(r => !r.IsHidden)
                        .Average(r => (double?)r.Rating) ?? 0,

                                        ReviewCount = p.Reviews
                        .Count(r => !r.IsHidden),

                    Variants = p.Variants
                        .Where(v => v.Status == ProductVariantStatus.Active)
                        .OrderBy(v => v.Id)
                        .Select(v => new ProductVariantResponse
                        {
                            Id = v.Id,
                            Sku = v.Sku,
                            Size = v.Size,
                            Color = v.Color,
                            Price = v.Price,
                            StockQuantity = v.StockQuantity
                        })
                        .ToList(),

                    Images = p.Images
                        .Where(i => i.ImageType == ProductImageType.Gallery)
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.SortOrder)
                        .ThenBy(i => i.Id)
                        .Select(i => new ProductImageResponse
                        {
                            Id = i.Id,
                            Color = i.Color,
                            ImageUrl = i.ImageUrl,
                            IsPrimary = i.IsPrimary,
                            SortOrder = i.SortOrder,
                            AltText = i.AltText
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (product == null)
            {
                throw new NotFoundException("Product not found.");
            }

            product.AverageRating = Math.Round(
                product.AverageRating,
                1,
                MidpointRounding.AwayFromZero);

            return product;
        }
    }
}