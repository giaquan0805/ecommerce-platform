using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.AI.DTOs.Packages.Admin;
using ecommerce_platform.Features.AI.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Linq.Expressions;

namespace ecommerce_platform.Features.AI.Services
{
    public class AdminAIPackageService : IAdminAIPackageService
    {
        private readonly AppDbContext _context;

        private const decimal MaxPrice = 9999999999999999.99m;

        public AdminAIPackageService(AppDbContext context)
        {
            _context = context;
        }

        // GET ALL PACKAGES
        public async Task<PagedResult<AdminAIPackageResponse>>
            GetPackagesAsync(AdminAIPackageQueryParameters query)
        {
            if (query.Page < 1 ||
                query.PageSize < 1 ||
                query.PageSize > 50)
            {
                throw new BadRequestException(
                    "Invalid pagination parameters.");
            }

            if (query.Search?.Length > 100)
            {
                throw new BadRequestException(
                    "Search must not exceed 100 characters.");
            }

            var packages = _context.AIPackages
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim()
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_");

                var pattern = $"%{search}%";

                packages = packages.Where(p =>
                    EF.Functions.ILike(p.Name, pattern, "\\") ||
                    (p.Description != null &&
                     EF.Functions.ILike(p.Description, pattern, "\\")));
            }

            if (query.IsActive.HasValue)
            {
                packages = packages.Where(p =>
                    p.IsActive == query.IsActive.Value);
            }

            var totalCount = await packages.CountAsync();

            var skip = ((long)query.Page - 1) * query.PageSize;

            var items = new List<AdminAIPackageResponse>();

            if (skip < totalCount)
            {
                items = await packages
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .Skip((int)skip)
                    .Take(query.PageSize)
                    .Select(PackageProjection)
                    .ToListAsync();
            }

            return new PagedResult<AdminAIPackageResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        // GET PACKAGE BY ID
        public async Task<AdminAIPackageResponse>
            GetPackageByIdAsync(long id)
        {
            var package = await _context.AIPackages
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(PackageProjection)
                .FirstOrDefaultAsync();

            if (package == null)
            {
                throw new NotFoundException("AI package not found.");
            }

            return package;
        }

        // CREATE PACKAGE
        public async Task<AdminAIPackageResponse> CreatePackageAsync(
            CreateAIPackageRequest request)
        {
            ValidatePackage(
                request.Name,
                request.Description,
                request.Price,
                request.TotalCredits,
                request.DurationDays);

            var name = request.Name.Trim();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await LockPackagesTableAsync();

            await EnsureUniqueNameAsync(name);

            var package = new AIPackage
            {
                Name = name,
                Description = NormalizeDescription(request.Description),
                Price = request.Price,
                TotalCredits = request.TotalCredits,
                DurationDays = request.DurationDays,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.AIPackages.Add(package);

            await SavePackageChangesAsync();

            await transaction.CommitAsync();

            return MapToResponse(package);
        }

        // UPDATE PACKAGE
        public async Task<AdminAIPackageResponse> UpdatePackageAsync(
            long id,
            UpdateAIPackageRequest request)
        {
            ValidatePackage(
                request.Name,
                request.Description,
                request.Price,
                request.TotalCredits,
                request.DurationDays);

            var name = request.Name.Trim();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await LockPackagesTableAsync();

            var package = await _context.AIPackages
                .FirstOrDefaultAsync(p => p.Id == id);

            if (package == null)
            {
                throw new NotFoundException("AI package not found.");
            }

            await EnsureUniqueNameAsync(name, id);

            package.Name = name;
            package.Description =
                NormalizeDescription(request.Description);

            package.Price = request.Price;
            package.TotalCredits = request.TotalCredits;
            package.DurationDays = request.DurationDays;
            package.UpdatedAt = DateTime.UtcNow;

            await SavePackageChangesAsync();

            await transaction.CommitAsync();

            return MapToResponse(package);
        }

        // ACTIVATE PACKAGE
        public async Task ActivatePackageAsync(long id)
        {
            await ChangePackageStatusAsync(id, true);
        }

        // DEACTIVATE PACKAGE
        public async Task DeactivatePackageAsync(long id)
        {
            await ChangePackageStatusAsync(id, false);
        }

        // PRIVATE METHODS

        private async Task ChangePackageStatusAsync(
            long id,
            bool isActive)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            await LockPackagesTableAsync();

            var package = await _context.AIPackages
                .FirstOrDefaultAsync(p => p.Id == id);

            if (package == null)
            {
                throw new NotFoundException("AI package not found.");
            }

            if (package.IsActive == isActive)
            {
                throw new BadRequestException(
                    isActive
                        ? "AI package is already active."
                        : "AI package is already inactive.");
            }

            package.IsActive = isActive;
            package.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        private async Task EnsureUniqueNameAsync(
            string name,
            long? excludedId = null)
        {
            var normalizedName = name.ToUpperInvariant();

            var exists = await _context.AIPackages
                .AnyAsync(p =>
                    p.Name.ToUpper() == normalizedName &&
                    (!excludedId.HasValue ||
                     p.Id != excludedId.Value));

            if (exists)
            {
                throw new ConflictException(
                    "An AI package with this name already exists.");
            }
        }

        private async Task LockPackagesTableAsync()
        {
            await _context.Database.ExecuteSqlRawAsync(
                """
                LOCK TABLE "AIPackages"
                IN SHARE ROW EXCLUSIVE MODE
                """);
        }

        private async Task SavePackageChangesAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == PostgresErrorCodes.UniqueViolation &&
                      pg.ConstraintName == "IX_AIPackages_Name")
            {
                throw new ConflictException(
                    "An AI package with this name already exists.");
            }
        }

        private static void ValidatePackage(
            string name,
            string? description,
            decimal price,
            int totalCredits,
            int durationDays)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                name.Length > 100)
            {
                throw new BadRequestException(
                    "Package name is required and must not exceed 100 characters.");
            }

            if (description?.Length > 500)
            {
                throw new BadRequestException(
                    "Description must not exceed 500 characters.");
            }

            if (price <= 0 ||
                price > MaxPrice ||
                decimal.Round(price, 2) != price)
            {
                throw new BadRequestException(
                    "Invalid package price.");
            }

            if (totalCredits <= 0)
            {
                throw new BadRequestException(
                    "Total credits must be greater than zero.");
            }

            if (durationDays < 1 || durationDays > 365)
            {
                throw new BadRequestException(
                    "Duration must be between 1 and 365 days.");
            }
        }

        private static string? NormalizeDescription(
            string? description)
        {
            return string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();
        }

        private static readonly
            Expression<Func<AIPackage, AdminAIPackageResponse>>
            PackageProjection = p => new AdminAIPackageResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                TotalCredits = p.TotalCredits,
                DurationDays = p.DurationDays,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            };

        private static AdminAIPackageResponse MapToResponse(
            AIPackage package)
        {
            return new AdminAIPackageResponse
            {
                Id = package.Id,
                Name = package.Name,
                Description = package.Description,
                Price = package.Price,
                TotalCredits = package.TotalCredits,
                DurationDays = package.DurationDays,
                IsActive = package.IsActive,
                CreatedAt = package.CreatedAt,
                UpdatedAt = package.UpdatedAt
            };
        }
    }
}