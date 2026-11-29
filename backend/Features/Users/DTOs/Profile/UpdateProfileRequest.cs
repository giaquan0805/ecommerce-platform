using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Users.DTOs.Profile
{
    public class UpdateProfileRequest
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }
    }
}