using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertServiceTests
{
    private readonly ColorConvertService service = new();

    [Fact]
    public void TryConvert_ValidText_ReturnsTheFormats()
    {
        bool converted = service.TryConvert("  #FF0000 ", out ColorConvertResult? result, out string error);

        Assert.True(converted);
        Assert.NotNull(result);
        Assert.Empty(error);
        Assert.Equal("#FF0000", result.Entries[0].Value);
    }

    [Fact]
    public void TryConvert_InvalidText_ReturnsTheError()
    {
        bool converted = service.TryConvert("rgb(1 2)", out ColorConvertResult? result, out string error);

        Assert.False(converted);
        Assert.Null(result);
        Assert.Contains("rgb()", error);
    }

    [Fact]
    public void TryConvert_Empty_ReturnsAnError()
    {
        Assert.False(service.TryConvert("   ", out _, out string error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void ConvertSrgb_Pixel_MatchesTheEquivalentText()
    {
        ColorConvertResult fromPixel = service.ConvertSrgb(0x66, 0x33, 0x99, 0x80);
        service.TryConvert("#66339980", out ColorConvertResult? fromText, out _);

        Assert.NotNull(fromText);
        Assert.Equal(fromText.Entries, fromPixel.Entries, new EntryComparer());
        Assert.Equal(fromText.Swatch, fromPixel.Swatch);
    }

    [Fact]
    public void Convert_StraightAlphaPixel_KeepsTheAlpha()
    {
        ColorConvertResult result = service.Convert(ColorConvertColor.FromSrgbBytes(255, 255, 255, 0));

        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 0), result.Swatch);
        Assert.Equal("#00FFFFFF", result.Entries[1].Value);
    }

    [Fact]
    public void TryConvert_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => service.TryConvert(null!, out _, out _));
    }

    private sealed class EntryComparer : IEqualityComparer<ColorConvertEntry>
    {
        public bool Equals(ColorConvertEntry? x, ColorConvertEntry? y)
        {
            return x is not null && y is not null && x.Name == y.Name && x.Value == y.Value;
        }

        public int GetHashCode(ColorConvertEntry obj)
        {
            return HashCode.Combine(obj.Name, obj.Value);
        }
    }
}
