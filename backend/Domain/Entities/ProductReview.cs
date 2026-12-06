namespace ecommerce_platform.Domain.Entities
{
    public class ProductReview
    {
        public long Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public long ProductId { get; set; }

        public long OrderItemId { get; set; }

        public int Rating { get; set; }

        public string? Comment { get; set; }

        public bool IsHidden { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public ApplicationUser? User { get; set; }
        
        public Product? Product { get; set; }
        
        public OrderItem? OrderItem { get; set; }
    }
}