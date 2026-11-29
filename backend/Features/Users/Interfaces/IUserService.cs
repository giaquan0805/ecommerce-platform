using ecommerce_platform.Features.Users.DTOs.Profile;

namespace ecommerce_platform.Features.Users.Interfaces
{
    public interface IUserService
    {
        Task<UserProfileResponse> GetProfileAsync(string userId);

        Task UpdateProfileAsync(string userId, UpdateProfileRequest request);

        Task ChangePasswordAsync(string userId, ChangePasswordRequest request);
    }
}