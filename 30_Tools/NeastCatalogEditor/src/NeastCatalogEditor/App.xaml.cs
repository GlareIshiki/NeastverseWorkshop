using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;
using NeastCatalogEditor.Views;

namespace NeastCatalogEditor;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;

    public App()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Logger（最初に登録）
        services.AddSingleton<AppLogger>();

        // Schemas
        services.AddSingleton<SchemaRegistry>();

        // Services
        services.AddSingleton<AppSettingsService>();
        services.AddSingleton<CatalogFileService>();
        services.AddSingleton<SearchService>();
        services.AddSingleton<ValidationService>();
        services.AddSingleton<CrossReferenceService>();
        services.AddTransient<UndoRedoService>();
        services.AddSingleton<SaeFileService>();
        services.AddSingleton<ThemeService>();
        services.AddSingleton<AudioPlaybackHelper>();
        services.AddSingleton<AudioNormalizeService>();

        // ViewModels
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<CatalogListViewModel>();
        services.AddTransient<CatalogEditorViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<AudioNormalizeViewModel>();

        // Views
        services.AddSingleton<MainWindow>();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var logger = _serviceProvider.GetRequiredService<AppLogger>();
        logger.Info("App", "NeastCatalogEditor starting");
        logger.CleanOldLogs();

        var settings = _serviceProvider.GetRequiredService<AppSettingsService>();
        settings.Load();
        logger.Info("App", $"CatalogBasePath = {settings.CatalogBasePath}");

        var themeService = _serviceProvider.GetRequiredService<ThemeService>();
        themeService.ApplySavedTheme();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        var logger = _serviceProvider.GetRequiredService<AppLogger>();
        logger.Info("App", "NeastCatalogEditor exiting");
        logger.Dispose();

        _serviceProvider.Dispose();
        base.OnExit(e);
    }

    public static T GetService<T>() where T : class
    {
        return ((App)Current)._serviceProvider.GetRequiredService<T>();
    }
}
