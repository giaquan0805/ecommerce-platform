using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Users.DTOs.Addresses;
using ecommerce_platform.Features.Users.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ecommerce_platform.Features.Users.Services
{
    public class UserAddressService : IUserAddressService
    {
        private const int MaxAddressesPerUser = 10;
        private readonly AppDbContext _context;

        public UserAddressService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<UserAddressResponse>> GetAddressesAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var addresses = await _context.UserAddresses
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .ToListAsync(cancellationToken);

            return addresses.Select(MapToResponse).ToList();
        }

        public async Task<UserAddressResponse> GetAddressByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            var address = await GetOwnedAddressAsync(
                userId,
                id,
                cancellationToken);

            return MapToResponse(address);
        }

        public async Task<UserAddressResponse> CreateAddressAsync(
            string userId,
            CreateUserAddressRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            await LockUserAsync(userId, cancellationToken);

            var addressCount = await _context.UserAddresses
                .CountAsync(a => a.UserId == userId, cancellationToken);

            if (addressCount >= MaxAddressesPerUser)
            {
                throw new BadRequestException(
                    $"You can only have up to {MaxAddressesPerUser} addresses.");
            }

            var isDefault = addressCount == 0 || request.IsDefault;

            if (isDefault && addressCount > 0)
            {
                await _context.UserAddresses
                    .Where(a => a.UserId == userId && a.IsDefault)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(a => a.IsDefault, false),
                        cancellationToken);
            }

            var address = new UserAddress
            {
                UserId = userId,
                ReceiverName = request.ReceiverName.Trim(),
                ReceiverPhone = request.ReceiverPhone.Trim(),
                Province = request.Province.Trim(),
                Ward = request.Ward.Trim(),
                AddressLine = request.AddressLine.Trim(),
                IsDefault = isDefault,
                CreatedAt = DateTime.UtcNow
            };

            _context.UserAddresses.Add(address);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(address);
        }

        public async Task<UserAddressResponse> UpdateAddressAsync(
            string userId,
            long id,
            UpdateUserAddressRequest request,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            await LockUserAsync(userId, cancellationToken);

            var address = await GetOwnedAddressAsync(
                userId,
                id,
                cancellationToken);

            address.ReceiverName = request.ReceiverName.Trim();
            address.ReceiverPhone = request.ReceiverPhone.Trim();
            address.Province = request.Province.Trim();
            address.Ward = request.Ward.Trim();
            address.AddressLine = request.AddressLine.Trim();

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return MapToResponse(address);
        }

        public async Task DeleteAddressAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            await LockUserAsync(userId, cancellationToken);

            var address = await GetOwnedAddressAsync(
                userId,
                id,
                cancellationToken);

            var wasDefault = address.IsDefault;

            _context.UserAddresses.Remove(address);

            await _context.SaveChangesAsync(cancellationToken);

            if (wasDefault)
            {
                var newDefaultAddress = await _context.UserAddresses
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.CreatedAt)
                    .ThenByDescending(a => a.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (newDefaultAddress != null)
                {
                    newDefaultAddress.IsDefault = true;

                    await _context.SaveChangesAsync(cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);
        }

        public async Task SetDefaultAddressAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(cancellationToken);

            await LockUserAsync(userId, cancellationToken);

            var address = await GetOwnedAddressAsync(
                userId,
                id,
                cancellationToken);

            if (address.IsDefault)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            await _context.UserAddresses
                .Where(a => a.UserId == userId && a.IsDefault)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(a => a.IsDefault, false),
                    cancellationToken);

            address.IsDefault = true;

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        private static UserAddressResponse MapToResponse(UserAddress address)
        {
            return new UserAddressResponse
            {
                Id = address.Id,
                ReceiverName = address.ReceiverName,
                ReceiverPhone = address.ReceiverPhone,
                Province = address.Province,
                Ward = address.Ward,
                AddressLine = address.AddressLine,
                IsDefault = address.IsDefault,
                CreatedAt = address.CreatedAt
            };
        }

        private async Task<UserAddress> GetOwnedAddressAsync(
            string userId,
            long id,
            CancellationToken cancellationToken)
        {
            var address = await _context.UserAddresses
                .FirstOrDefaultAsync(
                    a => a.Id == id && a.UserId == userId,
                    cancellationToken);

            if (address == null)
            {
                throw new NotFoundException("Address not found.");
            }

            return address;
        }

        private async Task LockUserAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            var users = await _context.Users
                .FromSqlInterpolated(
                    $@"SELECT * FROM ""AspNetUsers""
               WHERE ""Id"" = {userId}
               FOR UPDATE")
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (users.Count == 0)
            {
                throw new NotFoundException("User not found.");
            }
        }
    }
}