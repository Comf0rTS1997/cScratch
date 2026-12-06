using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptMetadataParserTests
{
    private const string FullHeader = """
        /**
          {
            "api":1,
            "name":"Add Slashes",
            "description":"Escapes your text",
            "author":"Ivan",
            "icon":"quote",
            "tags":"add,slashes,escape",
            "bias": -0.1
          }
        **/

        function main(state) {}
        """;

    [Fact]
    public void Parse_ValidBlock_ReadsAllFields()
    {
        ScriptMetadata metadata = ScriptMetadataParser.Parse(FullHeader);

        Assert.Equal(new ScriptMetadata("Add Slashes", "Escapes your text", "add,slashes,escape", "Ivan", "quote", -0.1), metadata);
    }

    [Fact]
    public void Parse_TrailingCommaAndComments_AreAccepted()
    {
        const string code = "/**\n{\n // why not\n \"name\": \"Lenient\",\n}\n**/";

        ScriptMetadata metadata = ScriptMetadataParser.Parse(code);

        Assert.Equal("Lenient", metadata.Name);
    }

    [Fact]
    public void Parse_MissingAndWrongTypedFields_AreNullWithZeroBias()
    {
        const string code = "/** { \"name\": 42, \"tags\": [\"a\"], \"bias\": \"high\" } **/";

        ScriptMetadata metadata = ScriptMetadataParser.Parse(code);

        Assert.Equal(new ScriptMetadata(null, null, null, null, null, 0), metadata);
    }

    [Fact]
    public void Parse_Icon_IsLowercased()
    {
        const string code = "/** { \"icon\": \"HTML\" } **/";

        ScriptMetadata metadata = ScriptMetadataParser.Parse(code);

        Assert.Equal("html", metadata.Icon);
    }

    [Theory]
    [InlineData("0.5", 0.5)]
    [InlineData("-0.2", -0.2)]
    [InlineData("3", 3)]
    public void Parse_Bias_ReadsNumber(string json, double expected)
    {
        string code = "/** { \"bias\": " + json + " } **/";

        ScriptMetadata metadata = ScriptMetadataParser.Parse(code);

        Assert.Equal(expected, metadata.Bias);
    }

    [Fact]
    public void Parse_CloseMarkerBeforeOpenMarker_UsesFirstCloseAfterOpen()
    {
        const string code = "// **/ stray\n/** { \"name\": \"Late\" } **/";

        ScriptMetadata metadata = ScriptMetadataParser.Parse(code);

        Assert.Equal("Late", metadata.Name);
    }

    [Theory]
    [InlineData("function main(state) {}")]
    [InlineData("/** { \"name\": \"Unclosed\" }")]
    public void Parse_MissingBlock_Throws(string code)
    {
        FormatException exception = Assert.Throws<FormatException>(() => ScriptMetadataParser.Parse(code));

        Assert.Contains("not found", exception.Message);
    }

    [Fact]
    public void Parse_BadJson_Throws()
    {
        const string code = "/** { \"name\": } **/";

        FormatException exception = Assert.Throws<FormatException>(() => ScriptMetadataParser.Parse(code));

        Assert.StartsWith("Invalid metadata JSON", exception.Message);
    }

    [Theory]
    [InlineData("[1, 2]")]
    [InlineData("\"text\"")]
    public void Parse_NonObjectJson_Throws(string json)
    {
        string code = "/** " + json + " **/";

        FormatException exception = Assert.Throws<FormatException>(() => ScriptMetadataParser.Parse(code));

        Assert.Equal("Metadata isn't a JSON object", exception.Message);
    }
}
