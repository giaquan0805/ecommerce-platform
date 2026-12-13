using System.ComponentModel.DataAnnotations;

namespace ecommerce_platform.Features.Products.DTOs.Seller
{
    public class UpdateProductVariantRequest
    {
        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Price { get; set; }
    }
}