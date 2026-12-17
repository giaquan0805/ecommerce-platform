namespace ecommerce_platform.Features.Checkout.DTOs
{
    public class CheckoutPreviewResponse
    {
        public long AddressId { get; set; }

        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string ShippingAddress { get; set; } = string.Empty;

        public string PreviewHash { get; set; } = string.Empty;

        public List<CheckoutShopResponse> Shops { get; set; } = [];

        public int TotalShops => Shops.Count;

        public int TotalItems =>
            Shops.Sum(s => s.Items.Count);

        public long TotalQuantity =>
            Shops.Sum(s => s.Items.Sum(i => (long)i.Quantity));

        public decimal Subtotal =>
            Shops.Sum(s => s.Subtotal);

        public decimal TotalShippingFee =>
            Shops.Sum(s => s.ShippingFee);

        public decimal TotalAmount =>
            Subtotal + TotalShippingFee;
    }
}