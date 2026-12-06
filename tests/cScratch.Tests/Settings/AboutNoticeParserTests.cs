using System.Collections;

namespace cScratch.Tests.Settings;

public sealed class AboutNoticeParserTests
{
    private const string TwoDependencies = """
        # Third-Party Notices

        Intro paragraph.

        ---

        ## alpha

        The first library.

        - License: MIT

        ```
        MIT License text
        ## not a heading
        ```

        ---

        ## beta

        - License: Apache License 2.0

        Apache text

        ---
        """;

    private static readonly Lazy<Func<string, object>> parse = new(SettingsAppAssembly.LoadParseNotices);
    private static readonly Lazy<Func<string, string>> normalizeLicence = new(SettingsAppAssembly.LoadNormalizeLicence);

    [SettingsAppFact]
    public void Parse_TwoDependencies_ReturnsOneEntryPerHeadingInOrder()
    {
        List<dynamic> entries = EntriesOf(parse.Value(TwoDependencies));

        Assert.Equal(2, entries.Count);
        Assert.Equal("alpha", (string)entries[0].Name);
        Assert.Equal("beta", (string)entries[1].Name);
    }

    [SettingsAppFact]
    public void Parse_Licence_IsReadFromTheLicenceLineAndShortened()
    {
        List<dynamic> entries = EntriesOf(parse.Value(TwoDependencies));

        Assert.Equal("MIT", (string)entries[0].Licence);
        Assert.Equal("Apache-2.0", (string)entries[1].Licence);
        Assert.True((bool)entries[0].HasLicence);
    }

    [SettingsAppFact]
    public void Parse_EntryText_DropsHeadingFencesAndSeparatorsButKeepsTheRest()
    {
        List<dynamic> entries = EntriesOf(parse.Value(TwoDependencies));

        string expected = "The first library.\n\n- License: MIT\n\nMIT License text\n## not a heading";
        Assert.Equal(expected, (string)entries[0].Text);
    }

    [SettingsAppFact]
    public void Parse_Introduction_DropsTheTitleAndTheRuleButKeepsTheText()
    {
        dynamic document = parse.Value(TwoDependencies);

        string intro = ((string)document.IntroMarkdown).Trim();
        Assert.Equal("Intro paragraph.", intro);
    }

    [SettingsAppFact]
    public void Parse_NoDependencyHeadings_PutsEverythingInTheIntroduction()
    {
        dynamic document = parse.Value("Just a paragraph.\n\nAnother one.");

        Assert.Empty(EntriesOf(document));
        Assert.Contains("Another one.", (string)document.IntroMarkdown, StringComparison.Ordinal);
    }

    [SettingsAppFact]
    public void Parse_EntryWithoutLicenceLine_HasNoBadge()
    {
        List<dynamic> entries = EntriesOf(parse.Value("## gamma\n\nSome text."));

        Assert.Equal(string.Empty, (string)entries[0].Licence);
        Assert.False((bool)entries[0].HasLicence);
    }

    [SettingsAppFact]
    public void Parse_WindowsLineEndings_SplitsTheSameWay()
    {
        List<dynamic> entries = EntriesOf(parse.Value(TwoDependencies.ReplaceLineEndings("\r\n")));

        Assert.Equal(2, entries.Count);
        Assert.Equal("MIT", (string)entries[0].Licence);
    }

    [SettingsAppFact]
    public void Parse_NullMarkdown_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => parse.Value(null!));
    }

    [SettingsAppTheory]
    [InlineData("MIT", "MIT")]
    [InlineData("MIT License", "MIT")]
    [InlineData("Apache License 2.0", "Apache-2.0")]
    [InlineData("Apache License, Version 2.0", "Apache-2.0")]
    [InlineData("BSD-3-Clause", "BSD-3-Clause")]
    [InlineData("BSD 3-Clause License", "BSD-3-Clause")]
    [InlineData("BSD 2-Clause", "BSD-2-Clause")]
    [InlineData("Unicode License V3", "Unicode-3.0")]
    [InlineData("  ISC  ", "ISC")]
    [InlineData("Some Custom Licence", "Some Custom Licence")]
    public void NormalizeLicence_KnownNames_BecomeShortBadges(string name, string expected)
    {
        Assert.Equal(expected, normalizeLicence.Value(name));
    }

    private static List<dynamic> EntriesOf(object document)
    {
        dynamic typed = document;
        return [.. ((IEnumerable)typed.Entries).Cast<dynamic>()];
    }
}
