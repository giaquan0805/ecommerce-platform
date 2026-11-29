using ecommerce_platform.Common.Constants;
using ecommerce_platform.Common.Exceptions;
using ecommerce_platform.Data;
using ecommerce_platform.Domain.Entities;
using ecommerce_platform.Features.Auth.DTOs;
using ecommerce_platform.Features.Auth.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ecommerce_platform.Features.Auth.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _dbContext;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IJwtTokenService _jwtTokenService;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            AppDbContext dbContext,
            SignInManager<ApplicationUser> signInManager,
            IJwtTokenService jwtTokenService)
        {
            _userManager = userManager;
            _dbContext = dbContext;
            _signInManager = signInManager;
            _jwtTokenService = jwtTokenService;
        }

        public async Task RegisterAsync(RegisterRequest request)
        {
            var fullName = request.FullName.Trim();
            var userName = request.UserName.Trim();
            var email = request.Email.Trim();

            // Check duplicate username
            var existingUserName = await _userManager.FindByNameAsync(userName);

            if (existingUserName != null)
            {
                throw new ConflictException("Username already exists.");
            }

            // Check duplicate email
            var existingEmail = await _userManager.FindByEmailAsync(email);

            if (existingEmail != null)
            {
                throw new ConflictException("Email alread   y exists.");
            }

            // Begin transaction
            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // Create user
                var user = new ApplicationUser
                {
                    FullName = fullName,
                    UserName = userName,
                    Email = email,
                    EmailConfirmed = false,
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await _userManager.CreateAsync(user, request.Password);

                if (!createResult.Succeeded)
                {
                    if (createResult.Errors.Any(e =>
                        e.Code == "DuplicateUserName" ||
                        e.Code == "DuplicateEmail"))
                    {
                        throw new ConflictException("Username or email already exists.");
                    }

                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));

                    throw new BadRequestException(errors);
                }

                // Assign default role
                var roleResult = await _userManager.AddToRoleAsync(user, RoleConstants.Customer);

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException($"Failed to assign Customer role: {errors}");
                }

                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (
                ex.InnerException is PostgresException pgEx &&
                pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync();

                switch (pgEx.ConstraintName)
                {
                    case "UserNameIndex": throw new ConflictException("Username already exists.");

                    case "EmailIndex": throw new ConflictException("Email already exists.");

                    default: throw;
                }
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var identifier = request.Identifier.Trim();

            var user = identifier.Contains('@')
                ? await _userManager.FindByEmailAsync(identifier)
                : await _userManager.FindByNameAsync(identifier);

            if (user == null)
            {
                throw new UnauthorizedException("Invalid username, email or password.");
            }

            var signInResult = await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

            if (!signInResult.Succeeded)
            {
                throw new UnauthorizedException("Invalid username, email or password.");
            }

            if (string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Email))
            {
                throw new InvalidOperationException("User account data is invalid.");
            }

            var roles = await _userManager.GetRolesAsync(user);
            var tokenResult = _jwtTokenService.GenerateToken(user, roles);

            return new AuthResponse
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                Roles = roles,
                AccessToken = tokenResult.AccessToken,
                ExpiresAt = tokenResult.ExpiresAt
            };
        }
    }
}