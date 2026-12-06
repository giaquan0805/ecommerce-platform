using ecommerce_platform.Features.Users.DTOs.Addresses;

namespace ecommerce_platform.Features.Users.Interfaces
{
    public interface IUserAddressService
    {
        Task<List<UserAddressResponse>> GetAddressesAsync(
            string userId,
            CancellationToken cancellationToken = default);

        Task<UserAddressResponse> GetAddressByIdAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);

        Task<UserAddressResponse> CreateAddressAsync(
            string userId,
            CreateUserAddressRequest request,
            CancellationToken cancellationToken = default);

        Task<UserAddressResponse> UpdateAddressAsync(
            string userId,
            long id,
            UpdateUserAddressRequest request,
            CancellationToken cancellationToken = default);

        Task DeleteAddressAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);

        Task SetDefaultAddressAsync(
            string userId,
            long id,
            CancellationToken cancellationToken = default);
    }
}