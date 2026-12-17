using System.Linq.Expressions;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Models;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Domain.Enums;
using ecommerce_platform.Features.Shops.DTOs.Admin;
using ecommerce_platform.Features.Shops.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Shops.Services
{
    public class AdminShopService : IAdminShopService
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminShopService(
            AppDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<PagedResult<AdminShopResponse>> GetShopsAsync(
            AdminShopQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            var shops = _context.Shops
                .AsNoTracking()
                .AsQueryable();

            if (query.Status.HasValue)
            {
                shops = shops.Where(
                    x => x.Status == query.Status.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = EscapeLikePattern(query.Search.Trim());
                var pattern = $"%{search}%";

                shops = shops.Where(x =>
                    EF.Functions.ILike(x.Name, pattern, "\\") ||
                    EF.Functions.ILike(x.Slug, pattern, "\\") ||
                    (x.Owner.Email != null &&
                     EF.Functions.ILike(x.Owner.Email, pattern, "\\")) ||
                    (x.Owner.FullName != null &&
                     EF.Functions.ILike(x.Owner.FullName, pattern, "\\")));
            }

            var totalCount = await shops.CountAsync(cancellationToken);

            var skip = (long)(query.Page - 1) * query.PageSize;

            var items = new List<AdminShopResponse>();

            if (skip < totalCount)
            {
                items = await shops
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Skip((int)skip)
                    .Take(query.PageSize)
                    .Select(ShopProjection)
                    .ToListAsync(cancellationToken);
            }

            return new PagedResult<AdminShopResponse>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<AdminShopResponse> GetShopByIdAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            var shop = await _context.Shops
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(ShopProjection)
                .FirstOrDefaultAsync(cancellationToken);

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }

        public async Task ApproveShopAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            // 1. Lấy OwnerId, chưa khóa Shop
            var ownerId = await _context.Shops
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => s.OwnerId)
                .FirstOrDefaultAsync(cancellationToken);

            if (ownerId == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            // 2. Lock User trước
            await LockUserAsync(ownerId, cancellationToken);

            // 3. Lock Shop sau
            var shop = await LockShopAsync(id, cancellationToken);

            // 4. Kiểm tra lại OwnerId sau khi Lock
            if (shop.OwnerId != ownerId)
            {
                throw new ConflictException(
                    "Shop owner has changed. Please try again.");
            }

            EnsureShopStatus(shop, ShopStatus.Pending);

            var owner = await _userManager.FindByIdAsync(ownerId);

            if (owner == null)
            {
                throw new NotFoundException("Shop owner not found.");
            }

            if (!await _userManager.IsInRoleAsync(owner, "Seller"))
            {
                var result = await _userManager.AddToRoleAsync(
                    owner,
                    "Seller");

                if (!result.Succeeded)
                {
                    if (result.Errors.Any(
                        x => x.Code == "ConcurrencyFailure"))
                    {
                        throw new ConflictException(
                            "User data has been modified. Please try again.");
                    }

                    var errors = string.Join(
                        ", ",
                        result.Errors.Select(x => x.Description));

                    throw new BadRequestException(errors);
                }
            }

            var now = DateTime.UtcNow;

            shop.Status = ShopStatus.Active;
            shop.RejectionReason = null;
            shop.ApprovedAt = now;
            shop.UpdatedAt = now;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task RejectShopAsync(
            long id,
            RejectShopRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await LockShopAsync(id, cancellationToken);

            EnsureShopStatus(shop, ShopStatus.Pending);

            shop.Status = ShopStatus.Rejected;
            shop.RejectionReason = request.Reason.Trim();
            shop.ApprovedAt = null;
            shop.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task SuspendShopAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await LockShopAsync(id, cancellationToken);

            EnsureShopStatus(shop, ShopStatus.Active);

            shop.Status = ShopStatus.Suspended;
            shop.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        public async Task RestoreShopAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    cancellationToken);

            var shop = await LockShopAsync(id, cancellationToken);

            EnsureShopStatus(shop, ShopStatus.Suspended);

            shop.Status = ShopStatus.Active;
            shop.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task<Shop> LockShopAsync(
            long id,
            CancellationToken cancellationToken)
        {
            var shops = await _context.Shops
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM ""Shops""
                    WHERE ""Id"" = {id}
                    FOR UPDATE")
                .ToListAsync(cancellationToken);

            var shop = shops.SingleOrDefault();

            if (shop == null)
            {
                throw new NotFoundException("Shop not found.");
            }

            return shop;
        }

        private async Task LockUserAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            var users = await _context.Users
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM ""AspNetUsers""
                    WHERE ""Id"" = {userId}
                    FOR UPDATE")
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (users.Count == 0)
            {
                throw new NotFoundException("Shop owner not found.");
            }
        }

        private static void EnsureShopStatus(
            Shop shop,
            ShopStatus expectedStatus)
        {
            if (shop.Status != expectedStatus)
            {
                throw new BadRequestException(
                    $"Shop must be in {expectedStatus} status.");
            }
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");
        }

        private static readonly Expression<Func<Shop, AdminShopResponse>>
            ShopProjection = shop => new AdminShopResponse
            {
                Id = shop.Id,
                OwnerId = shop.OwnerId,
                OwnerFullName = shop.Owner.FullName,
                OwnerEmail = shop.Owner.Email,
                Name = shop.Name,
                Slug = shop.Slug,
                Description = shop.Description,
                LogoUrl = shop.LogoUrl,
                BannerUrl = shop.BannerUrl,
                Status = shop.Status.ToString(),
                RejectionReason = shop.RejectionReason,
                DefaultShippingFee = shop.DefaultShippingFee,
                ProductCount = shop.Products.Count(),
                CreatedAt = shop.CreatedAt,
                UpdatedAt = shop.UpdatedAt,
                ApprovedAt = shop.ApprovedAt
            };
    }
}