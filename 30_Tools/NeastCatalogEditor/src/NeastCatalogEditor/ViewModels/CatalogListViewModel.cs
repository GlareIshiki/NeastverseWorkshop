using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class CatalogListViewModel : ObservableObject
{
    private readonly CatalogFileService _fileService;
    private readonly SearchService _searchService;
    private readonly AppLogger _logger;
    private List<CatalogItem> _allItems = [];

    [ObservableProperty]
    private CatalogSchemaDefinition? _schema;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _filteredCount;

    [ObservableProperty]
    private CatalogItemRow? _selectedItem;

    [ObservableProperty]
    private bool _isLoading;

    public ObservableCollection<CatalogItemRow> Items { get; } = [];

    public event Action<CatalogItemRow>? OnEditRequested;
    public event Action? OnCreateRequested;

    public CatalogListViewModel(CatalogFileService fileService, SearchService searchService, AppLogger logger)
    {
        _fileService = fileService;
        _searchService = searchService;
        _logger = logger;
    }

    public async Task LoadCategoryAsync(CatalogSchemaDefinition schema)
    {
        Schema = schema;
        SearchText = "";
        await RefreshAsync();
    }

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (Schema is null) return;

        IsLoading = true;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var schema = Schema;
            var items = await Task.Run(() => _fileService.LoadAll(schema));
            _allItems = items;
            TotalCount = _allItems.Count;
            ApplyFilter();
            _logger.Debug("CatalogList", $"Loaded {_allItems.Count} items for {schema.DisplayName} ({sw.ElapsedMilliseconds}ms)");
        }
        catch (Exception ex)
        {
            _logger.Error("CatalogList", $"Refresh failed: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (Schema is null) return;

        var filtered = string.IsNullOrWhiteSpace(SearchText)
            ? _allItems
            : _searchService.Filter(_allItems, Schema, SearchText);

        FilteredCount = filtered.Count;

        Items.Clear();
        foreach (var item in filtered)
        {
            var row = new CatalogItemRow
            {
                FilePath = item.FilePath,
                FileName = item.FileName,
                Data = item.Data,
                Id = item.Data[Schema.IdField]?.GetValue<string>() ?? "",
                Name = item.Data[Schema.NameField]?.GetValue<string>() ?? "",
                Schema = Schema,
            };

            // Build column values
            foreach (var field in Schema.Fields.Where(f => f.ShowInList))
            {
                var val = item.Data[field.JsonPropertyName];
                row.ColumnValues[field.JsonPropertyName] = FormatValue(val, field);
            }

            Items.Add(row);
        }
    }

    [RelayCommand]
    private void EditItem()
    {
        if (SelectedItem is not null)
            OnEditRequested?.Invoke(SelectedItem);
    }

    [RelayCommand]
    private void CreateNew()
    {
        OnCreateRequested?.Invoke();
    }

    [RelayCommand]
    private void DeleteItem()
    {
        if (SelectedItem is null || Schema is null) return;

        if (!Schema.IsArrayWrapper)
        {
            _fileService.DeleteItem(SelectedItem.FilePath);
        }
        _ = RefreshAsync();
    }

    private static string FormatValue(JsonNode? node, FieldDefinition field)
    {
        if (node is null) return "";

        try
        {
            return field.Type switch
            {
                FieldType.Bool => node.GetValue<bool>() ? "Yes" : "No",
                FieldType.Int => node.GetValue<int>().ToString(),
                FieldType.Float => node.GetValue<double>().ToString("F2"),
                FieldType.Array => $"[{(node as JsonArray)?.Count ?? 0} items]",
                FieldType.StringArray => $"[{(node as JsonArray)?.Count ?? 0} items]",
                FieldType.Color => "(Color)",
                FieldType.Object => "(Object)",
                _ => node.GetValue<string>(),
            };
        }
        catch
        {
            return node.ToJsonString();
        }
    }
}

public class CatalogItemRow
{
    public string FilePath { get; init; } = "";
    public string FileName { get; init; } = "";
    public JsonObject Data { get; init; } = new();
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public CatalogSchemaDefinition? Schema { get; init; }
    public Dictionary<string, string> ColumnValues { get; } = [];
}
