namespace ecommerce_platform.Features.Shops.DTOs.Admin
{
    public class AdminShopResponse
    {
        public long Id { get; set; }

        public string OwnerId { get; set; } = string.Empty;

        public string? OwnerFullName { get; set; }

        public string? OwnerEmail { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? LogoUrl { get; set; }

        public string? BannerUrl { get; set; }

        public string Status { get; set; } = string.Empty;

        public string? RejectionReason { get; set; }

        public decimal DefaultShippingFee { get; set; }

        public int ProductCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public DateTime? ApprovedAt { get; set; }
    }
}