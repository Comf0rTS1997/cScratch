using System.Text.Json;
using System.Text.Json.Serialization;

namespace cScratch.Core.Settings;

/// <summary>Writes a chord as its display string and reads anything unparseable as null so the caller can fall back.</summary>
public sealed class AppKeyChordJsonConverter : JsonConverter<AppKeyChord>
{
    public override AppKeyChord? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            reader.Skip();
            return null;
        }

        return AppKeyChord.TryParse(reader.GetString() ?? string.Empty, out AppKeyChord? chord) ? chord : null;
    }

    public override void Write(Utf8JsonWriter writer, AppKeyChord value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToDisplayString());
    }
}
