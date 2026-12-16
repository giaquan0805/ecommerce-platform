namespace ecommerce_platform.Features.Cart.DTOs
{
    public class CartResponse
    {
        public long? Id { get; set; }

        public List<CartShopResponse> Shops { get; set; } = [];

        public int TotalShops => Shops.Count;

        public int TotalItems =>
            Shops.Sum(s => s.TotalItems);

        public long TotalQuantity =>
            Shops.Sum(s => s.TotalQuantity);

        public decimal Subtotal =>
            Shops.Sum(s => s.Subtotal);

        public decimal AvailableSubtotal =>
            Shops.Sum(s => s.AvailableSubtotal);
    }
}