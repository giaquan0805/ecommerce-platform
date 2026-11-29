using ecommerce_platform.Features.Auth.DTOs;

namespace ecommerce_platform.Features.Auth.Interfaces
{
    public interface IAuthService
    {
        Task RegisterAsync(RegisterRequest request);

        Task<AuthResponse> LoginAsync(LoginRequest request);
    }
}