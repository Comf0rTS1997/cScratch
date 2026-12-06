using cScratch.Compare;
using cScratch.Editor;
using cScratch.Images;
using Microsoft.Extensions.DependencyInjection;

namespace cScratch.Settings;

/// <summary>Registers the Settings and About pages, the Compare and image reading workbench pages, and their services and view models.</summary>
public static class SettingsPagesRegistration
{
    public static IServiceCollection AddSettingsHelpComparePages(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddSingleton<ISettingsDialogService, SettingsDialogService>();
        AddFactory<SettingsPageViewModel>(services);
        services.AddSingleton(_ => AboutAppInfo.FromAssembly(typeof(AboutAppInfo).Assembly));
        services.AddSingleton<IAboutDocumentSource, AboutDocumentSource>();
        services.AddSingleton<IAboutService, AboutService>();
        AddFactory<AboutPageViewModel>(services);
        AddFactory<ScratchEditorChangeWatcher>(services);
        services.AddSingleton<ICompareWindowService, CompareWindowService>();
        services.AddSingleton<IImageReadService, ImageReadService>();
        services.AddSingleton<IImageReadDecoder, ImageReadDecoder>();
        services.AddSingleton<IImageReadOcr, ImageReadOcr>();
        services.AddSingleton<IImageReadPipeline, ImageReadPipeline>();
        services.AddSingleton<IImageReadPreviewFactory, ImageReadPreviewFactory>();
        services.AddSingleton<IImageReadInserter, ImageReadInserter>();
        return services;
    }

    /// <summary>Registers a transient plus a factory delegate, for view models that live as long as one page.</summary>
    private static void AddFactory<T>(IServiceCollection services)
        where T : class
    {
        services.AddTransient<T>();
        services.AddSingleton<Func<T>>(provider => provider.GetRequiredService<T>);
    }
}
