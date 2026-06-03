using System.Text.Json;
using System.Text.Json.Serialization;
using AliothStarlightNova.Core.Enums;

namespace AliothStarlightNova.Core.Helpers;

public sealed class BrandCategoryJsonConverter : JsonConverter<BrandCategory>
{
    public override BrandCategory Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (string.IsNullOrWhiteSpace(value))
            return BrandCategory.Peripherals;

        return value.Trim().ToLowerInvariant() switch
        {
            "smartlight" or "smartlights" => BrandCategory.SmartLights,
            "pccomponent" or "pccomponents" => BrandCategory.PcComponents,
            "peripheral" or "peripherals" => BrandCategory.Peripherals,
            "streaming" => BrandCategory.Streaming,
            _ => Enum.TryParse<BrandCategory>(value, true, out var result) ? result : BrandCategory.Peripherals
        };
    }

    public override void Write(Utf8JsonWriter writer, BrandCategory value, JsonSerializerOptions options)
    {
        var text = value switch
        {
            BrandCategory.SmartLights => "smartLights",
            BrandCategory.PcComponents => "pcComponents",
            BrandCategory.Peripherals => "peripherals",
            BrandCategory.Streaming => "streaming",
            _ => value.ToString()
        };

        writer.WriteStringValue(text);
    }
}
