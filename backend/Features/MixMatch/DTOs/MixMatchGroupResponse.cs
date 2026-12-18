using ecommerce_platform.Domain.Enums;

namespace ecommerce_platform.Features.MixMatch.DTOs
{
    public class MixMatchGroupResponse
    {
        public MixMatchGroup Group { get; set; }

        public List<MixMatchProductResponse> Products { get; set; } = [];
    }
}