using System.Text.Json;

namespace cScratch.Core.Scripting;

/// <summary>Reads the JSON header block that opens every script.</summary>
internal static class ScriptMetadataParser
{
    private const string BlockStart = "/**";
    private const string BlockEnd = "**/";
    private const string NameKey = "name";
    private const string DescriptionKey = "description";
    private const string TagsKey = "tags";
    private const string AuthorKey = "author";
    private const string IconKey = "icon";
    private const string BiasKey = "bias";
    private const double DefaultBias = 0;
    private const string MissingBlockMessage = "Metadata block /** ... **/ not found";
    private const string NotAnObjectMessage = "Metadata isn't a JSON object";
    private const string InvalidJsonMessagePrefix = "Invalid metadata JSON: ";

    private static readonly JsonDocumentOptions documentOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip
    };

    /// <summary>Throws FormatException when the block is missing or is not a JSON object.</summary>
    public static ScriptMetadata Parse(string code)
    {
        ArgumentNullException.ThrowIfNull(code);

        string json = ExtractBlock(code);
        using (JsonDocument document = ParseJson(json))
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new FormatException(NotAnObjectMessage);
            }

            return new ScriptMetadata(
                ReadString(root, NameKey),
                ReadString(root, DescriptionKey),
                ReadString(root, TagsKey),
                ReadString(root, AuthorKey),
                ReadString(root, IconKey)?.ToLowerInvariant(),
                ReadBias(root));
        }
    }

    private static string ExtractBlock(string code)
    {
        int start = code.IndexOf(BlockStart, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new FormatException(MissingBlockMessage);
        }

        int contentStart = start + BlockStart.Length;
        int end = code.IndexOf(BlockEnd, contentStart, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new FormatException(MissingBlockMessage);
        }

        return code[contentStart..end];
    }

    private static JsonDocument ParseJson(string json)
    {
        try
        {
            return JsonDocument.Parse(json, documentOptions);
        }
        catch (JsonException exception)
        {
            throw new FormatException(InvalidJsonMessagePrefix + exception.Message, exception);
        }
    }

    // Wrong-typed values read as missing, matching the original optional casts.
    private static string? ReadString(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out JsonElement value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return value.GetString();
    }

    private static double ReadBias(JsonElement root)
    {
        if (!root.TryGetProperty(BiasKey, out JsonElement value) || value.ValueKind != JsonValueKind.Number)
        {
            return DefaultBias;
        }

        return value.GetDouble();
    }
}
