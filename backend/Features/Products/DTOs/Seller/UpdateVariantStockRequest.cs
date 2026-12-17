using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class UpdateVariantStockRequest
    {
        [Required]
        [Range(0, int.MaxValue)]
        public int? StockQuantity { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int? ExpectedStockQuantity { get; set; }
    }
}