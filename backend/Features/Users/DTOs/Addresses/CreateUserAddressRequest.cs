using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Users.DTOs.Addresses
{
    public class CreateUserAddressRequest
    {
        [Required]
        [MaxLength(150)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        [RegularExpression(@"^0[0-9]{9}$", ErrorMessage = "Invalid phone number.")]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Province { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Ward { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; } = false;
    }
}