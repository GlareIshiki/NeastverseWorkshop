using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly SchemaRegistry _schemaRegistry;
    private readonly CatalogFileService _fileService;
    private readonly AppSettingsService _settingsService;
    private readonly ValidationService _validationService;
    private readonly CrossReferenceService _crossRefService;
    private readonly AppLogger _logger;

    [ObservableProperty]
    private int _totalFiles;

    [ObservableProperty]
    private int _totalCategories;

    [ObservableProperty]
    private string _catalogPath = "";

    [ObservableProperty]
    private int _validationErrorCount;

    [ObservableProperty]
    private int _referenceErrorCount;

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _searchResultText = "";

    [ObservableProperty]
    private bool _isLoading;

    public ObservableCollection<CategoryStat> CategoryStats { get; } = [];
    public ObservableCollection<ValidationErrorRow> ValidationErrors { get; } = [];
    public ObservableCollection<ReferenceErrorRow> ReferenceErrors { get; } = [];
    public ObservableCollection<SearchResultRow> SearchResults { get; } = [];

    public DashboardViewModel(
        SchemaRegistry schemaRegistry,
        CatalogFileService fileService,
        AppSettingsService settingsService,
        ValidationService validationService,
        CrossReferenceService crossRefService,
        AppLogger logger)
    {
        _schemaRegistry = schemaRegistry;
        _fileService = fileService;
        _settingsService = settingsService;
        _validationService = validationService;
        _crossRefService = crossRefService;
        _logger = logger;
    }

    public async Task RefreshAsync()
    {
        IsLoading = true;
        _logger.Info("Dashboard", "Refreshing...");
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            CatalogPath = _settingsService.CatalogBasePath;
            CategoryStats.Clear();

            var schemas = _schemaRegistry.GetAll();
            TotalCategories = schemas.Count;

            // ファイル統計はI/Oだけなので軽い → UIスレッドで実行
            var totalFiles = 0;
            foreach (var schema in schemas)
            {
                var (fileCount, totalSize) = _fileService.GetDirectoryStats(schema);
                totalFiles += fileCount;
                CategoryStats.Add(new CategoryStat
                {
                    CategoryName = schema.DisplayName,
                    FileCount = fileCount,
                    TotalSizeKB = totalSize / 1024.0,
                });
            }
            TotalFiles = totalFiles;

            _logger.Info("Dashboard", $"Stats loaded: {totalFiles} files in {schemas.Count} categories ({sw.ElapsedMilliseconds}ms)");

            // バリデーション＋相互参照チェックはバックグラウンドで実行
            await Task.Run(() => RunValidationBackground());

            _logger.Info("Dashboard", $"Refresh complete ({sw.ElapsedMilliseconds}ms)");
        }
        catch (Exception ex)
        {
            _logger.Error("Dashboard", "Refresh failed", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void RunValidationBackground()
    {
        try
        {
            var errors = _validationService.ValidateAll();
            var refErrors = _crossRefService.CheckAllReferences();

            // UIスレッドに戻してコレクション更新
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                ValidationErrors.Clear();
                ValidationErrorCount = errors.Count;
                foreach (var err in errors.Take(50))
                {
                    ValidationErrors.Add(new ValidationErrorRow
                    {
                        Category = err.Category,
                        ItemId = err.ItemId,
                        Field = err.FieldName,
                        Message = err.Message,
                        Severity = err.Severity.ToString(),
                    });
                }

                ReferenceErrors.Clear();
                ReferenceErrorCount = refErrors.Count;
                foreach (var err in refErrors.Take(50))
                {
                    ReferenceErrors.Add(new ReferenceErrorRow
                    {
                        Source = $"{err.SourceCategory}/{err.SourceId}",
                        Field = err.FieldName,
                        Target = $"{err.TargetCategory}/{err.TargetId}",
                    });
                }
            });
        }
        catch (Exception ex)
        {
            _logger.Error("Dashboard", "Validation failed", ex);
        }
    }

    [RelayCommand]
    private async Task RunValidationAsync()
    {
        IsLoading = true;
        try
        {
            await Task.Run(() => RunValidationBackground());
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void Search()
    {
        SearchResults.Clear();
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            SearchResultText = "";
            return;
        }

        var lower = SearchText.ToLowerInvariant();
        var count = 0;

        foreach (var schema in _schemaRegistry.GetAll())
        {
            var items = _fileService.LoadAll(schema);
            foreach (var item in items)
            {
                var id = item.Data[schema.IdField]?.GetValue<string>() ?? "";
                var name = item.Data[schema.NameField]?.GetValue<string>() ?? "";
                var fileName = item.FileName;

                // Search across ID, name, filename, and all string fields
                var matched = id.ToLowerInvariant().Contains(lower)
                    || name.ToLowerInvariant().Contains(lower)
                    || fileName.ToLowerInvariant().Contains(lower);

                if (!matched)
                {
                    foreach (var field in schema.Fields)
                    {
                        if (field.Type is FieldType.String or FieldType.TextArea or FieldType.Enum)
                        {
                            var val = item.Data[field.JsonPropertyName]?.GetValue<string>();
                            if (val?.ToLowerInvariant().Contains(lower) == true)
                            {
                                matched = true;
                                break;
                            }
                        }
                    }
                }

                if (matched)
                {
                    count++;
                    if (count <= 100)
                    {
                        SearchResults.Add(new SearchResultRow
                        {
                            Category = schema.DisplayName,
                            Id = id,
                            Name = name,
                            FileName = fileName,
                        });
                    }
                }
            }
        }

        SearchResultText = count > 100 ? $"{count} 件 (100件まで表示)" : $"{count} 件";
    }
}

public class CategoryStat
{
    public string CategoryName { get; init; } = "";
    public int FileCount { get; init; }
    public double TotalSizeKB { get; init; }
    public string SizeDisplay => TotalSizeKB < 1 ? $"{TotalSizeKB * 1024:F0} B" : $"{TotalSizeKB:F1} KB";
}

public class ValidationErrorRow
{
    public string Category { get; init; } = "";
    public string ItemId { get; init; } = "";
    public string Field { get; init; } = "";
    public string Message { get; init; } = "";
    public string Severity { get; init; } = "";
}

public class ReferenceErrorRow
{
    public string Source { get; init; } = "";
    public string Field { get; init; } = "";
    public string Target { get; init; } = "";
}

public class SearchResultRow
{
    public string Category { get; init; } = "";
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string FileName { get; init; } = "";
}
