using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Common.Validators;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Users.DTOs.Profile;
using ecommerce_platform.Features.Users.Interfaces;
using ecommerce_platform.Infrastructure.Storage.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace ecommerce_platform.Features.Users.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IImageStorageService _imageStorageService;
        private readonly ILogger<UserService> _logger;

        private const long MaxAvatarSize = 2 * 1024 * 1024;
        private const string AvatarFolder = "ecommerce-platform/users/avatars";

        public UserService(
            UserManager<ApplicationUser> userManager, 
            IImageStorageService imageStorageService,
            ILogger<UserService> logger)
        {
            _userManager = userManager;
            _imageStorageService = imageStorageService;
            _logger = logger;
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

        public async Task<AvatarResponse> UploadAvatarAsync(
            string userId,
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            var user = await GetUserAsync(userId);

            await ImageValidator.ValidateAsync(
                file,
                MaxAvatarSize,
                cancellationToken);

            var oldPublicId = user.AvatarPublicId;

            await using var stream = file.OpenReadStream();

            var uploadResult = await _imageStorageService.UploadAsync(
                stream,
                Path.GetFileName(file.FileName),
                AvatarFolder,
                cancellationToken);

            user.AvatarUrl = uploadResult.Url;
            user.AvatarPublicId = uploadResult.PublicId;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                await TryDeleteImageAsync(uploadResult.PublicId);

                HandleIdentityErrors(result);
            }

            await TryDeleteImageAsync(oldPublicId);

            return new AvatarResponse
            {
                AvatarUrl = uploadResult.Url
            };
        }

        public async Task DeleteAvatarAsync(string userId)
        {
            var user = await GetUserAsync(userId);

            var oldPublicId = user.AvatarPublicId;

            user.AvatarUrl = null;
            user.AvatarPublicId = null;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                HandleIdentityErrors(result);
            }

            await TryDeleteImageAsync(oldPublicId);
        }

        private async Task TryDeleteImageAsync(string? publicId)
        {
            if (string.IsNullOrWhiteSpace(publicId))
            {
                return;
            }

            try
            {
                await _imageStorageService.DeleteAsync(publicId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete image {PublicId} from storage.", publicId);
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