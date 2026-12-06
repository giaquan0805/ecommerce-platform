namespace ecommerce_platform.Features.Users.DTOs.Addresses
{
    public class UserAddressResponse
    {
        public long Id { get; set; }

        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string Province { get; set; } = string.Empty;

        public string Ward { get; set; } = string.Empty;

        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}