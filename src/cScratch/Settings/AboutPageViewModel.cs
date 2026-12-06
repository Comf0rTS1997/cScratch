using System.Globalization;
using cScratch.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Settings;

/// <summary>The About page: app identity, the privacy facts and the three licence texts, loaded when the page is first shown.</summary>
public sealed partial class AboutPageViewModel : ObservableObject
{
    private const string VersionFormat = "Version {0}";
    private const string TaglineText = "A scratchpad for transforming text";
    private const string AppLicenceMissingFormat = "The cScratch license couldn't be read: {0}";
    private const string NoticesMissingFormat = "The third-party notices couldn't be read: {0}";
    private const string ScriptLicenceMissingFormat = "The script library license couldn't be read: {0}";

    private readonly AboutAppInfo info;
    private readonly IAboutDocumentSource source;
    private readonly IMotionSettings motionSettings;
    private bool isLoaded;

    public AboutPageViewModel(AboutAppInfo info, IAboutDocumentSource source, IMotionSettings motionSettings)
    {
        this.info = info;
        this.source = source;
        this.motionSettings = motionSettings;
        NoticeEntries = [];
        AppLicence = string.Empty;
        AppLicenceError = string.Empty;
        NoticesError = string.Empty;
        ScriptLicence = string.Empty;
        ScriptLicenceError = string.Empty;
    }

    public string AppName => info.Name;

    public string Tagline => TaglineText;

    public string VersionText => string.Format(CultureInfo.CurrentCulture, VersionFormat, info.Version);

    public string Copyright => info.Copyright;

    /// <summary>Read live, so the cards enter with a motion only while Windows allows animations.</summary>
    public bool AreAnimationsEnabled => motionSettings.AreAnimationsEnabled;

    public bool HasAppLicenceError => AppLicenceError.Length > 0;

    public bool HasNoticesError => NoticesError.Length > 0;

    public bool HasScriptLicenceError => ScriptLicenceError.Length > 0;

    [ObservableProperty]
    public partial string AppLicence { get; private set; }

    [ObservableProperty]
    public partial bool IsAppLicenceLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAppLicenceError))]
    public partial string AppLicenceError { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<AboutNoticeEntry> NoticeEntries { get; private set; }

    [ObservableProperty]
    public partial bool IsNoticesLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoticesError))]
    public partial string NoticesError { get; private set; }

    [ObservableProperty]
    public partial string ScriptLicence { get; private set; }

    [ObservableProperty]
    public partial bool IsScriptLicenceLoading { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasScriptLicenceError))]
    public partial string ScriptLicenceError { get; private set; }

    /// <summary>Reads the three licence texts once; a later call, such as after the page was hidden and shown again, does nothing.</summary>
    public async Task LoadAsync()
    {
        if (isLoaded)
        {
            return;
        }

        isLoaded = true;
        await Task.WhenAll(LoadAppLicenceAsync(), LoadNoticesAsync(), LoadScriptLicenceAsync());
    }

    private async Task LoadAppLicenceAsync()
    {
        IsAppLicenceLoading = true;
        try
        {
            AppLicence = await source.ReadAppLicenceAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            AppLicenceError = string.Format(CultureInfo.CurrentCulture, AppLicenceMissingFormat, exception.Message);
        }
        finally
        {
            IsAppLicenceLoading = false;
        }
    }

    private async Task LoadNoticesAsync()
    {
        IsNoticesLoading = true;
        try
        {
            string markdown = await source.ReadNoticesAsync(CancellationToken.None);
            AboutNoticeDocument document = await Task.Run(() => AboutNoticeParser.Parse(markdown));
            NoticeEntries = document.Entries;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            NoticesError = string.Format(CultureInfo.CurrentCulture, NoticesMissingFormat, exception.Message);
        }
        finally
        {
            IsNoticesLoading = false;
        }
    }

    private async Task LoadScriptLicenceAsync()
    {
        IsScriptLicenceLoading = true;
        try
        {
            ScriptLicence = await source.ReadScriptLicenceAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ScriptLicenceError = string.Format(CultureInfo.CurrentCulture, ScriptLicenceMissingFormat, exception.Message);
        }
        finally
        {
            IsScriptLicenceLoading = false;
        }
    }
}
