using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Users.DTOs.Profile;
using ecommerce_platform.Features.Users.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace ecommerce_platform.Features.Users.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        private async Task<ApplicationUser> GetUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                throw new NotFoundException("User not found.");
            }

            return user;
        }

        public async Task<UserProfileResponse> GetProfileAsync(string userId)
        {
            var user = await GetUserAsync(userId);
            var roles = await _userManager.GetRolesAsync(user);

            return new UserProfileResponse
            {
                UserId = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                AvatarUrl = user.AvatarUrl,
                EmailConfirmed = user.EmailConfirmed,
                CreatedAt = user.CreatedAt,
                Roles = roles
            };
        }

        public async Task UpdateProfileAsync(string userId, UpdateProfileRequest request)
        {
            var user = await GetUserAsync(userId);

            user.FullName = request.FullName.Trim();

            var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim();

            if (user.PhoneNumber != phoneNumber)
            {
                user.PhoneNumber = phoneNumber;
                user.PhoneNumberConfirmed = false;
            }

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                HandleIdentityErrors(result);
            }
        }

        public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request)
        {
            var user = await GetUserAsync(userId);

            if (request.CurrentPassword == request.NewPassword)
            {
                throw new BadRequestException("New password must be different from current password.");
            }

            var result = await _userManager.ChangePasswordAsync(
                user,
                request.CurrentPassword,
                request.NewPassword);

            if (!result.Succeeded)
            {
                HandleIdentityErrors(result);
            }
        }

        private static void HandleIdentityErrors(IdentityResult result)
        {
            if (result.Errors.Any(e => e.Code == "ConcurrencyFailure"))
            {
                throw new ConflictException("User data has been modified. Please try again.");
            }

            var errors = string.Join(", ", result.Errors.Select(e => e.Description));

            throw new BadRequestException(errors);
        }
    }
}