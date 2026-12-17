namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class ReviewResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string? CustomerAvatarUrl { get; set; }

        public string Size { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public int Rating { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}