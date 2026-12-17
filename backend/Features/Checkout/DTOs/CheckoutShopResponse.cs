namespace ecommerce_platform.Features.Checkout.DTOs
{
    public class CheckoutShopResponse
    {
        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public string? ShopLogoUrl { get; set; }

        public List<CheckoutItemResponse> Items { get; set; } = [];

        public decimal ShippingFee { get; set; }

        public decimal Subtotal =>
            Items.Sum(i => i.TotalPrice);

        public decimal TotalAmount =>
            Subtotal + ShippingFee;
    }
}