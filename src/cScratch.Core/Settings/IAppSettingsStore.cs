namespace cScratch.Core.Settings;

public interface IAppSettingsStore
{
    AppSettings Load();

    void Save(AppSettings settings);

    event EventHandler<AppSettings>? Saved;
}
