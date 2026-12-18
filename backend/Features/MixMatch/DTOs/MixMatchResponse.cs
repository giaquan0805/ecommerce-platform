using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.MixMatch.DTOs
{
    public class MixMatchResponse
    {
        public long SourceProductId { get; set; }

        public long? SourceVariantId { get; set; }

        public string? SourceColor { get; set; }

        public MixMatchGroup SourceGroup { get; set; }

        public List<MixMatchGroupResponse> Groups { get; set; } = [];
    }
}