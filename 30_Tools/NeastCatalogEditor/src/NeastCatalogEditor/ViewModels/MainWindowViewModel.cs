using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly SchemaRegistry _schemaRegistry;
    private readonly AppSettingsService _settingsService;

    [ObservableProperty]
    private string _applicationTitle = "Neast Catalog Editor";

    [ObservableProperty]
    private object? _currentPage;

    [ObservableProperty]
    private bool _isCatalogPathSet;

    public ObservableCollection<NavigationCategory> NavigationItems { get; } = [];

    public MainWindowViewModel(SchemaRegistry schemaRegistry, AppSettingsService settingsService)
    {
        _schemaRegistry = schemaRegistry;
        _settingsService = settingsService;

        IsCatalogPathSet = !string.IsNullOrEmpty(_settingsService.CatalogBasePath);

        BuildNavigation();
    }

    private void BuildNavigation()
    {
        NavigationItems.Clear();

        var schemas = _schemaRegistry.GetAll();
        var groups = schemas.GroupBy(s => s.GroupName ?? "その他").OrderBy(g => GetGroupOrder(g.Key));

        foreach (var group in groups)
        {
            var category = new NavigationCategory
            {
                GroupName = group.Key,
                Items = new ObservableCollection<NavigationItem>(
                    group.Select(s => new NavigationItem
                    {
                        CategoryName = s.CategoryName,
                        DisplayName = s.DisplayName,
                        IconGlyph = s.IconGlyph ?? "\uE8A5",
                        IsReadOnly = s.IsReadOnly,
                    })
                )
            };
            NavigationItems.Add(category);
        }
    }

    private static int GetGroupOrder(string groupName) => groupName switch
    {
        "基本" => 0,
        "バトル" => 1,
        "マップ" => 2,
        "システム" => 3,
        _ => 99,
    };
}

public class NavigationCategory
{
    public string GroupName { get; init; } = "";
    public ObservableCollection<NavigationItem> Items { get; init; } = [];
}

public class NavigationItem
{
    public string CategoryName { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string IconGlyph { get; init; } = "";
    public bool IsReadOnly { get; init; }
}
