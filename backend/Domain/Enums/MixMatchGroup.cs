using System.Text.Json.Serialization;

namespace ecommerce_platform.Domain.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter<MixMatchGroup>))]
    public enum MixMatchGroup
    {
        Unspecified = 0,
        Top = 1,
        Bottom = 2,
        Footwear = 3,
        Bag = 4,
        Dress = 5,
        Outerwear = 6,
        Accessory = 7
    }
}