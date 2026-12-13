using ecommerce_platform.Features.Products.DTOs.Seller;

namespace ecommerce_platform.Features.Products.DTOs.Admin
{
    public class AdminProductDetailResponse
        : AdminProductListResponse
    {
        public string OwnerId { get; set; } = string.Empty;

        public string? OwnerFullName { get; set; }

        public string? OwnerEmail { get; set; }

        public string ShopStatus { get; set; } = string.Empty;

        public bool IsCategoryActive { get; set; }

        public string? Description { get; set; }

        public string? Material { get; set; }

        public string? Gender { get; set; }

        public string? BlockReason { get; set; }

        public DateTime? BlockedAt { get; set; }

        public List<SellerProductVariantResponse> Variants
        {
            get;
            set;
        } = new();

        public List<SellerProductImageResponse> Images
        {
            get;
            set;
        } = new();
    }
}