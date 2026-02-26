using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettingsService _settingsService;

    [ObservableProperty]
    private string _catalogBasePath = "";

    [ObservableProperty]
    private string _statusMessage = "";

    public event Action? OnSettingsChanged;

    public SettingsViewModel(AppSettingsService settingsService)
    {
        _settingsService = settingsService;
        CatalogBasePath = settingsService.CatalogBasePath;
    }

    [RelayCommand]
    private void BrowseCatalogPath()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Neastverseプロジェクトフォルダを選択",
        };

        if (dialog.ShowDialog() == true)
        {
            CatalogBasePath = dialog.FolderName;
        }
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settingsService.CatalogBasePath = CatalogBasePath;
        _settingsService.Save();
        StatusMessage = "設定を保存しました";
        OnSettingsChanged?.Invoke();
    }

    [RelayCommand]
    private void AutoDetectPath()
    {
        // Try to detect Neastverse project path
        var candidates = new[]
        {
            @"K:\Work\UnityProject\NeastverseProject\Neastverse",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "NeastverseProject", "Neastverse"),
        };

        foreach (var path in candidates)
        {
            if (Directory.Exists(Path.Combine(path, "Assets", "_Project", "Catalog")))
            {
                CatalogBasePath = path;
                StatusMessage = $"自動検出: {path}";
                return;
            }
        }

        StatusMessage = "プロジェクトフォルダが見つかりませんでした";
    }
}
