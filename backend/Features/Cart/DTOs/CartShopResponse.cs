namespace ecommerce_platform.Features.Cart.DTOs
{
    public class CartShopResponse
    {
        public long ShopId { get; set; }

        public string ShopName { get; set; } = string.Empty;

        public string? ShopLogoUrl { get; set; }

        public decimal DefaultShippingFee { get; set; }

        public List<CartItemResponse> Items { get; set; } = [];

        public int TotalItems => Items.Count;

        public long TotalQuantity =>
            Items.Sum(i => (long)i.Quantity);

        public decimal Subtotal =>
            Items.Sum(i => i.TotalPrice);

        public decimal AvailableSubtotal =>
            Items.Where(i => i.IsAvailable)
                .Sum(i => i.TotalPrice);
    }
}