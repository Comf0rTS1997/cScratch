using cScratch.Core.Settings;

namespace cScratch.Tests.Settings;

public sealed class AppEditorFontTests
{
    [Theory]
    [InlineData("Cascadia Mono", "Cascadia Mono")]
    [InlineData("  Consolas  ", "Consolas")]
    [InlineData("Segoe UI Variable", "Segoe UI Variable")]
    [InlineData("Courier New, Consolas", "Courier New, Consolas")]
    public void NormalizeFamily_KeepsAUsableNameTrimmed(string family, string expected)
    {
        Assert.Equal(expected, AppEditorFont.NormalizeFamily(family));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("C:\\Fonts\\Mine.ttf")]
    [InlineData("/fonts/mine.ttf")]
    [InlineData("ms-appx:///Assets/Mine.ttf#Mine")]
    [InlineData("Mine#Bold")]
    [InlineData("Mine\nFont")]
    [InlineData("Mine\0Font")]
    public void NormalizeFamily_BlankOrUnsafeName_BecomesTheDefault(string? family)
    {
        Assert.Equal(AppEditorFont.DefaultFamily, AppEditorFont.NormalizeFamily(family));
    }

    [Fact]
    public void NormalizeFamily_NameLongerThanTheLimit_BecomesTheDefault()
    {
        string tooLong = new('a', AppEditorFont.MaxFamilyLength + 1);

        Assert.Equal(AppEditorFont.DefaultFamily, AppEditorFont.NormalizeFamily(tooLong));
    }

    [Fact]
    public void NormalizeFamily_NameAtTheLimit_IsKept()
    {
        string longest = new('a', AppEditorFont.MaxFamilyLength);

        Assert.Equal(longest, AppEditorFont.NormalizeFamily(longest));
    }

    [Theory]
    [InlineData(15, 15)]
    [InlineData(8, 8)]
    [InlineData(48, 48)]
    [InlineData(7.99, 8)]
    [InlineData(48.01, 48)]
    [InlineData(0, 8)]
    [InlineData(-30, 8)]
    [InlineData(1000, 48)]
    [InlineData(12.34, 12.3)]
    [InlineData(12.56, 12.6)]
    public void ClampSize_LimitsToTheRangeAndRoundsToOneDecimal(double size, double expected)
    {
        Assert.Equal(expected, AppEditorFont.ClampSize(size));
    }

    [Fact]
    public void ClampSize_NaN_BecomesTheDefaultSize()
    {
        Assert.Equal(AppEditorFont.DefaultSize, AppEditorFont.ClampSize(double.NaN));
    }

    [Fact]
    public void ClampSize_Infinity_StopsAtTheLimits()
    {
        Assert.Equal(AppEditorFont.MaxSize, AppEditorFont.ClampSize(double.PositiveInfinity));
        Assert.Equal(AppEditorFont.MinSize, AppEditorFont.ClampSize(double.NegativeInfinity));
    }

    [Theory]
    [InlineData("Cascadia Mono", "Cascadia Mono, Consolas")]
    [InlineData("Consolas", "Consolas, Cascadia Mono")]
    [InlineData("consolas", "consolas, Cascadia Mono")]
    [InlineData("Arial", "Arial, Cascadia Mono, Consolas")]
    [InlineData("Courier New", "Courier New, Cascadia Mono")]
    [InlineData("Cascadia Code", "Cascadia Code, Cascadia Mono")]
    [InlineData("Foo, Bar", "Foo, Bar, Cascadia Mono")]
    [InlineData("Lucida Console", "Lucida Console, Cascadia Mono")]
    [InlineData("Segoe UI Variable", "Segoe UI Variable, Consolas")]
    [InlineData("Foo,,  Consolas ,", "Foo, Consolas, Cascadia Mono")]
    [InlineData(",,", "Cascadia Mono, Consolas")]
    public void BuildFamilyChain_PutsTheChosenFamilyFirstAndAddsTheDefaultsOnceWhileTheyFit(string family, string expected)
    {
        Assert.Equal(expected, AppEditorFont.BuildFamilyChain(family));
    }

    [Theory]
    [InlineData("Arial")]
    [InlineData("Courier New")]
    [InlineData("Foo, Bar")]
    [InlineData("Segoe UI Variable")]
    public void BuildFamilyChain_NeverExceedsTheLengthLimit(string family)
    {
        Assert.True(AppEditorFont.BuildFamilyChain(family).Length <= AppEditorFont.MaxFamilyLength);
    }

    [Fact]
    public void BuildFamilyChain_NameAtTheLimit_IsNotExtended()
    {
        string longest = new('a', AppEditorFont.MaxFamilyLength);

        Assert.Equal(longest, AppEditorFont.BuildFamilyChain(longest));
    }

    [Fact]
    public void BuildFamilyChain_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => AppEditorFont.BuildFamilyChain(null!));
    }

    [Fact]
    public void Default_ChainMatchesTheFontTheEditorAlwaysUsed()
    {
        Assert.Equal("Cascadia Mono, Consolas", AppEditorFont.Default.FamilyChain);
        Assert.Equal(15, AppEditorFont.Default.Size);
    }

    [Fact]
    public void Create_NormalizesBothParts()
    {
        AppEditorFont font = AppEditorFont.Create("  Lucida Console ", 99);

        Assert.Equal("Lucida Console", font.Family);
        Assert.Equal(AppEditorFont.MaxSize, font.Size);
    }

    [Fact]
    public void Create_DefaultValues_EqualTheDefaultFont()
    {
        Assert.Equal(AppEditorFont.Default, AppEditorFont.Create(AppEditorFont.DefaultFamily, AppEditorFont.DefaultSize));
    }

    [Fact]
    public void AppSettingsDefault_UsesTheDefaultFont()
    {
        Assert.Equal(AppEditorFont.DefaultFamily, AppSettings.Default.EditorFontFamily);
        Assert.Equal(AppEditorFont.DefaultSize, AppSettings.Default.EditorFontSize);
    }
}
