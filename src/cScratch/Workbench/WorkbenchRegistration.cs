using cScratch.Core.Tools.Barcodes;
using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Colors;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Hashing;
using cScratch.Core.Tools.UnicodeEscapes;
using cScratch.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace cScratch.Workbench;

/// <summary>Registers the workbench, its tool pages and the services and Core engines they use.</summary>
public static class WorkbenchRegistration
{
    public static IServiceCollection AddWorkbenchAndTools(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        AddWorkbench(services);
        AddCoreEngines(services);
        AddToolServices(services);
        AddToolPages(services);
        AddByteTextTools(services);
        AddUnicodeEscapeTools(services);
        return services;
    }

    private static void AddWorkbench(IServiceCollection services)
    {
        services.AddSingleton<IWorkbenchService, WorkbenchService>();
        services.AddTransient<WorkbenchHomeViewModel>();
        AddFactory<WorkbenchHomePage>(services);
    }

    private static void AddCoreEngines(IServiceCollection services)
    {
        services.AddSingleton<CipherCatalog>();
        services.AddSingleton<HashCatalog>();
        services.AddSingleton<ICipherService, CipherService>();
        services.AddSingleton<ICipherKeyGenerator, CipherKeyGenerator>();
        services.AddSingleton<IHashService, HashService>();
        services.AddSingleton<IBarcodeCatalog, BarcodeCatalog>();
        services.AddSingleton<IBarcodeGenerator, BarcodeGenerator>();
        services.AddSingleton<IBarcodeReader, BarcodeReader>();
        services.AddSingleton<IColorConvertService, ColorConvertService>();
    }

    private static void AddToolServices(IServiceCollection services)
    {
        services.AddSingleton<ToolCatalog>();
        services.AddSingleton<IToolClipboard, ToolClipboard>();
        services.AddSingleton<IToolFileSaver, ToolFileSaver>();
        services.AddSingleton<IToolPageService, ToolPageService>();
        services.AddSingleton<IToolRunner, ToolRunner>();
        services.AddSingleton<IColorPickDecoder, ColorPickDecoder>();

        // The home page opens the pages through the runner, which needs the workbench that holds the home page, so it is resolved lazily.
        services.AddSingleton<Func<IToolRunner>>(provider => provider.GetRequiredService<IToolRunner>);

        // Every page owns its own target tracker, because each follows the editor only while it is visible.
        services.AddTransient<ToolTargetTracker>();
    }

    private static void AddToolPages(IServiceCollection services)
    {
        services.AddTransient<CodeGeneratorPageViewModel>();
        AddFactory<CodeGeneratorPage>(services);
        AddCipherPageFactory(services);
        services.AddTransient<HashPageViewModel>();
        AddFactory<HashPage>(services);
        services.AddTransient<ColorConvertPageViewModel>();
        AddFactory<ColorConvertPage>(services);
        services.AddTransient<ColorPickPageViewModel>();
        AddFactory<ColorPickPage>(services);
    }

    /// <summary>Registers a factory that builds an encrypt or decrypt page, because each page is fixed to one direction when it is created.</summary>
    private static void AddCipherPageFactory(IServiceCollection services)
    {
        services.AddSingleton<Func<CipherDirection, CipherPage>>(provider => direction =>
            ActivatorUtilities.CreateInstance<CipherPage>(provider, ActivatorUtilities.CreateInstance<CipherPageViewModel>(provider, direction)));
    }

    /// <summary>Registers the converter engine and the page factory, which takes the direction because one page type serves both.</summary>
    private static void AddByteTextTools(IServiceCollection services)
    {
        services.AddSingleton<ByteTextEncodingCatalog>();
        services.AddSingleton<ByteTextConverter>();
        services.AddSingleton<Func<ByteTextDirection, ByteTextPage>>(provider => direction =>
        {
            ByteTextPageViewModel viewModel = ActivatorUtilities.CreateInstance<ByteTextPageViewModel>(provider, direction);
            return ActivatorUtilities.CreateInstance<ByteTextPage>(provider, viewModel);
        });
    }

    /// <summary>Registers the converter engine and the page factory, which takes the direction because one page type serves both.</summary>
    private static void AddUnicodeEscapeTools(IServiceCollection services)
    {
        services.AddSingleton<UnicodeEscapeConverter>();
        services.AddSingleton<Func<UnicodeEscapeDirection, UnicodeEscapePage>>(provider => direction =>
        {
            UnicodeEscapePageViewModel viewModel = ActivatorUtilities.CreateInstance<UnicodeEscapePageViewModel>(provider, direction);
            return ActivatorUtilities.CreateInstance<UnicodeEscapePage>(provider, viewModel);
        });
    }

    /// <summary>Registers a transient plus a factory delegate, for pages that are created on first use.</summary>
    private static void AddFactory<T>(IServiceCollection services)
        where T : class
    {
        services.AddTransient<T>();
        services.AddSingleton<Func<T>>(provider => provider.GetRequiredService<T>);
    }
}
