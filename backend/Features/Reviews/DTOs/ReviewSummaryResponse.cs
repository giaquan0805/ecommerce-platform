namespace ecommerce_platform.Features.Reviews.DTOs
{
    public class ReviewSummaryResponse
    {
        public long ProductId { get; set; }

        public double AverageRating { get; set; }

        public int ReviewCount { get; set; }

        public int FiveStarCount { get; set; }

        public int FourStarCount { get; set; }

        public int ThreeStarCount { get; set; }

        public int TwoStarCount { get; set; }

        public int OneStarCount { get; set; }
    }
}