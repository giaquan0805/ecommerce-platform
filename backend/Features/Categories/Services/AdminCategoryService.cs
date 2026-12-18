using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Categories.DTOs.Admin;
using ecommerce_platform.Features.Categories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Categories.Services
{
    public class AdminCategoryService : IAdminCategoryService
    {
        private readonly AppDbContext _context;

        public AdminCategoryService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<AdminCategoryResponse>> GetCategoriesAsync(
            AdminCategoryQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            if (query.RootOnly && query.ParentId.HasValue)
            {
                throw new BadRequestException(
                    "RootOnly and ParentId cannot be used together.");
            }

            var categories = _context.Categories
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = EscapeLikePattern(query.Search.Trim());
                var pattern = $"%{search}%";

                categories = categories.Where(x =>
                    EF.Functions.ILike(x.Name, pattern, "\\") ||
                    EF.Functions.ILike(x.Slug, pattern, "\\"));
            }

            if (query.IsActive.HasValue)
            {
                categories = categories.Where(
                    x => x.IsActive == query.IsActive.Value);
            }

            if (query.RootOnly)
            {
                categories = categories.Where(
                    x => x.ParentId == null);
            }
            else if (query.ParentId.HasValue)
            {
                categories = categories.Where(
                    x => x.ParentId == query.ParentId.Value);
            }

            var totalCount = await categories.CountAsync(
                cancellationToken);

            var skip = (long)(query.Page - 1) * query.PageSize;

            var items = new List<AdminCategoryResponse>();

            if (skip < totalCount)
            {
                items = await categories
                    .OrderBy(x => x.Name)
                    .ThenBy(x => x.Id)
                    .Skip((int)skip)
                    .Take(query.PageSize)
                    .Select(CategoryProjection)
                    .ToListAsync(cancellationToken);
            }

            return new PagedResult<AdminCategoryResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<AdminCategoryResponse> GetCategoryByIdAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            var category = await _context.Categories
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(CategoryProjection)
                .FirstOrDefaultAsync(cancellationToken);

            if (category == null)
            {
                throw new NotFoundException("Category not found.");
            }

            return category;
        }

        public async Task<AdminCategoryResponse> CreateCategoryAsync(
            CreateCategoryRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockCategoryHierarchyAsync(cancellationToken);

            await ValidateParentAsync(
                null,
                request.ParentId,
                cancellationToken);

            var name = request.Name.Trim();

            var slug = await GenerateUniqueSlugAsync(
                name,
                cancellationToken);

            var category = new Category
            {
                Name = name,
                Slug = slug,
                ParentId = request.ParentId,
                IsActive = true,
                MixMatchGroup = request.MixMatchGroup
            };

            _context.Categories.Add(category);

            await _context.SaveChangesAsync(cancellationToken);

            var response = await GetCategoryByIdAsync(
                category.Id,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task<AdminCategoryResponse> UpdateCategoryAsync(
            long id,
            UpdateCategoryRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockCategoryHierarchyAsync(cancellationToken);

            var category = await GetCategoryAsync(
                id,
                cancellationToken);

            if (category.ParentId != request.ParentId)
            {
                await ValidateParentAsync(
                    id,
                    request.ParentId,
                    cancellationToken);
            }

            category.Name = request.Name.Trim();
            category.ParentId = request.ParentId;

            if (request.MixMatchGroup.HasValue)
            {
                category.MixMatchGroup = request.MixMatchGroup.Value;
            }

            await _context.SaveChangesAsync(cancellationToken);

            var response = await GetCategoryByIdAsync(
                id,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return response;
        }

        public async Task ActivateCategoryAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockCategoryHierarchyAsync(cancellationToken);

            var category = await GetCategoryAsync(
                id,
                cancellationToken);

            if (category.IsActive)
            {
                throw new BadRequestException(
                    "Category is already active.");
            }

            await ValidateParentAsync(
                id,
                category.ParentId,
                cancellationToken);

            category.IsActive = true;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task DeactivateCategoryAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            await LockCategoryHierarchyAsync(cancellationToken);

            var category = await GetCategoryAsync(
                id,
                cancellationToken);

            if (!category.IsActive)
            {
                throw new BadRequestException(
                    "Category is already inactive.");
            }

            var hasActiveChildren = await _context.Categories
                .AnyAsync(
                    x => x.ParentId == id && x.IsActive,
                    cancellationToken);

            if (hasActiveChildren)
            {
                throw new BadRequestException(
                    "Category cannot be deactivated while it has active child categories.");
            }

            category.IsActive = false;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<Category> GetCategoryAsync(
            long id,
            CancellationToken cancellationToken)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

            if (category == null)
            {
                throw new NotFoundException("Category not found.");
            }

            return category;
        }

        private async Task ValidateParentAsync(
            long? categoryId,
            long? parentId,
            CancellationToken cancellationToken)
        {
            if (!parentId.HasValue)
            {
                return;
            }

            if (categoryId == parentId)
            {
                throw new BadRequestException(
                    "A category cannot be its own parent.");
            }

            var visited = new HashSet<long>();
            var currentParentId = parentId;

            while (currentParentId.HasValue)
            {
                if (currentParentId == categoryId ||
                    !visited.Add(currentParentId.Value))
                {
                    throw new BadRequestException(
                        "Circular category hierarchy is not allowed.");
                }

                var parent = await _context.Categories
                    .AsNoTracking()
                    .Where(x => x.Id == currentParentId.Value)
                    .Select(x => new
                    {
                        x.Id,
                        x.ParentId,
                        x.IsActive
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (parent == null)
                {
                    throw new BadRequestException(
                        "Parent category does not exist.");
                }

                if (!parent.IsActive)
                {
                    throw new BadRequestException(
                        "Parent category and its ancestors must be active.");
                }

                currentParentId = parent.ParentId;
            }
        }

        private async Task LockCategoryHierarchyAsync(
            CancellationToken cancellationToken)
        {
            await _context.Database.ExecuteSqlRawAsync(
                "LOCK TABLE \"Categories\" IN SHARE ROW EXCLUSIVE MODE",
                cancellationToken);
        }

        private async Task<string> GenerateUniqueSlugAsync(
            string name,
            CancellationToken cancellationToken)
        {
            var baseSlug = GenerateSlug(name);
            var slug = baseSlug;
            var suffix = 2;

            while (await _context.Categories.AnyAsync(
                x => x.Slug == slug,
                cancellationToken))
            {
                slug = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return slug;
        }

        private static string GenerateSlug(string name)
        {
            var normalized = name
                .Trim()
                .ToLowerInvariant()
                .Replace('đ', 'd')
                .Normalize(NormalizationForm.FormD);

            var builder = new StringBuilder();

            foreach (var character in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character)
                    != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }

            var slug = Regex.Replace(
                builder.ToString(),
                @"[^a-z0-9]+",
                "-")
                .Trim('-');

            if (string.IsNullOrWhiteSpace(slug))
            {
                slug = "category";
            }

            if (slug.Length > 150)
            {
                slug = slug[..150].TrimEnd('-');
            }

            return slug;
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        private static readonly Expression<Func<Category, AdminCategoryResponse>>
            CategoryProjection = category => new AdminCategoryResponse
            {
                Id = category.Id,
                Name = category.Name,
                Slug = category.Slug,
                ParentId = category.ParentId,
                ParentName = category.Parent != null
                    ? category.Parent.Name
                    : null,
                IsActive = category.IsActive,
                ChildrenCount = category.Children.Count(),
                ProductCount = category.Products.Count(),
                MixMatchGroup = category.MixMatchGroup,
            };
    }
}