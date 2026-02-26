using System.IO;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class CatalogListPage : Page
{
    private readonly CatalogListViewModel _viewModel;
    private readonly CatalogFileService _fileService;
    private readonly AppLogger _logger;
    private readonly string _categoryName;
    private FileSystemWatcher? _fileWatcher;

    // Inline detail editing state
    private CatalogSchemaDefinition? _schema;
    private CatalogItemRow? _editingItem;
    private JsonObject? _editData;
    private bool _hasInlineChanges;
    private bool _suppressSelectionChange;

    public event Action<CatalogItemRow>? EditRequested;
    public event Action? CreateRequested;

    public CatalogListPage(string categoryName)
    {
        _categoryName = categoryName;
        _viewModel = App.GetService<CatalogListViewModel>();
        _fileService = App.GetService<CatalogFileService>();
        _logger = App.GetService<AppLogger>();
        DataContext = _viewModel;
        InitializeComponent();

        _viewModel.OnEditRequested += item => EditRequested?.Invoke(item);
        _viewModel.OnCreateRequested += () => CreateRequested?.Invoke();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _schema = App.GetService<SchemaRegistry>().Get(_categoryName);
        if (_schema is null) return;

        if (_schema.IsReadOnly)
            CreateButton.Visibility = Visibility.Collapsed;

        HeaderText.Text = _schema.DisplayName;
        BuildColumns(_schema);
        ItemsGrid.ItemsSource = _viewModel.Items;

        await _viewModel.LoadCategoryAsync(_schema);
        UpdateStatus();

        SetupFileWatcher(_schema);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _fileWatcher?.Dispose();
        _fileWatcher = null;
    }

    private void SetupFileWatcher(CatalogSchemaDefinition schema)
    {
        try
        {
            var dir = _fileService.GetCatalogDirectory(schema);
            if (!Directory.Exists(dir)) return;

            _fileWatcher = new FileSystemWatcher(dir, "*.json")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime,
                EnableRaisingEvents = true,
                IncludeSubdirectories = schema.CatalogSubPath == "Scenarios",
            };

            _fileWatcher.Changed += OnFileChanged;
            _fileWatcher.Created += OnFileChanged;
            _fileWatcher.Deleted += OnFileChanged;
            _fileWatcher.Renamed += (_, _) => OnFileChanged(null, null!);
        }
        catch
        {
            // Silently ignore if watcher fails
        }
    }

    private void OnFileChanged(object? sender, FileSystemEventArgs e)
    {
        Dispatcher.InvokeAsync(() =>
        {
            StatusText.Text = "外部変更を検出しました。更新ボタンで再読込...";
        });
    }

    private void BuildColumns(CatalogSchemaDefinition schema)
    {
        ItemsGrid.Columns.Clear();

        foreach (var field in schema.Fields.Where(f => f.ShowInList))
        {
            var column = new DataGridTextColumn
            {
                Header = field.DisplayName,
                Width = new DataGridLength(field.ListColumnWidth),
                Binding = new Binding($"ColumnValues[{field.JsonPropertyName}]"),
            };

            ItemsGrid.Columns.Add(column);
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _viewModel.SearchText = SearchBox.Text;
        UpdateStatus();
    }

    // ─── Selection & Detail Panel ──────────────────────────────────

    private void OnItemSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSelectionChange) return;

        if (ItemsGrid.SelectedItem is CatalogItemRow item)
        {
            // Check unsaved changes before switching
            if (_hasInlineChanges && _editingItem is not null)
            {
                var result = MessageBox.Show(
                    "未保存の変更があります。保存しますか？",
                    "確認",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    SaveInlineChanges();
                }
                else if (result == MessageBoxResult.Cancel)
                {
                    // Revert selection
                    _suppressSelectionChange = true;
                    ItemsGrid.SelectedItem = _editingItem;
                    _suppressSelectionChange = false;
                    return;
                }
            }

            LoadDetailPanel(item);
        }
        else
        {
            HideDetailPanel();
        }
    }

    private void LoadDetailPanel(CatalogItemRow item)
    {
        if (_schema is null) return;

        _editingItem = item;
        _editData = JsonHelper.DeepClone(item.Data)?.AsObject();
        _hasInlineChanges = false;

        if (_editData is null) return;

        // Update header
        var id = _editData[_schema.IdField]?.GetValue<string>() ?? "";
        var name = _editData[_schema.NameField]?.GetValue<string>() ?? "";
        DetailTitle.Text = string.IsNullOrEmpty(name) ? id : $"{id} - {name}";
        DetailSubtitle.Text = item.FileName;

        // Build form
        BuildDetailForm();

        // Show panel
        ShowDetailPanel();
        UpdateDetailChangeIndicator();
        DetailStatusText.Text = "";

        _logger.Debug("CatalogList", $"Detail panel opened: {item.FileName}");
    }

    private void BuildDetailForm()
    {
        if (_schema is null || _editData is null) return;

        DetailFormPanel.Children.Clear();

        foreach (var field in _schema.Fields)
        {
            var control = FormBuilder.CreateControl(field, _editData, (propertyName, value) =>
            {
                if (_editData is null || _schema is null) return;
                _editData[propertyName] = value;
                _hasInlineChanges = true;
                UpdateDetailChangeIndicator();

                // Update header if id/name changed
                if (propertyName == _schema.IdField || propertyName == _schema.NameField)
                {
                    var newId = _editData[_schema.IdField]?.GetValue<string>() ?? "";
                    var newName = _editData[_schema.NameField]?.GetValue<string>() ?? "";
                    DetailTitle.Text = string.IsNullOrEmpty(newName) ? newId : $"{newId} - {newName}";
                }
            });

            if (control is not null)
                DetailFormPanel.Children.Add(control);
        }
    }

    private void ShowDetailPanel()
    {
        DetailPanel.Visibility = Visibility.Visible;
        DetailSplitter.Visibility = Visibility.Visible;
        DetailColumn.Width = new GridLength(420);
        DetailColumn.MinWidth = 320;
    }

    private void HideDetailPanel()
    {
        DetailPanel.Visibility = Visibility.Collapsed;
        DetailSplitter.Visibility = Visibility.Collapsed;
        DetailColumn.Width = new GridLength(0);
        DetailColumn.MinWidth = 0;
        _editingItem = null;
        _editData = null;
        _hasInlineChanges = false;
    }

    private void UpdateDetailChangeIndicator()
    {
        DetailChangeIndicator.Visibility = _hasInlineChanges ? Visibility.Visible : Visibility.Collapsed;
        DetailSaveButton.IsEnabled = _hasInlineChanges;
    }

    // ─── Detail Panel Buttons ──────────────────────────────────────

    private void OnDetailSaveClick(object sender, RoutedEventArgs e)
    {
        SaveInlineChanges();
    }

    private async void SaveInlineChanges()
    {
        if (_editData is null || _editingItem is null || _schema is null) return;

        try
        {
            if (_schema.IsArrayWrapper)
            {
                SaveArrayWrapperItem();
            }
            else
            {
                _fileService.SaveItem(_editingItem.FilePath, _editData);
            }

            _hasInlineChanges = false;
            UpdateDetailChangeIndicator();
            DetailStatusText.Text = $"保存完了: {_editingItem.FileName}";
            _logger.Info("CatalogList", $"Inline save: {_editingItem.FileName}");

            // Refresh the list to show updated values
            await RefreshListKeepSelectionAsync();
        }
        catch (Exception ex)
        {
            DetailStatusText.Text = $"保存エラー: {ex.Message}";
            _logger.Error("CatalogList", $"Inline save failed: {ex.Message}");
        }
    }

    private void SaveArrayWrapperItem()
    {
        if (_editData is null || _editingItem is null || _schema is null) return;
        if (_schema.ArrayWrapperProperty is null) return;

        // Reload all items from the file, replace the matching one, save back
        var node = JsonHelper.ParseFile(_editingItem.FilePath);
        if (node is not JsonObject wrapper) return;
        if (wrapper[_schema.ArrayWrapperProperty] is not JsonArray array) return;

        var idField = _schema.IdField;
        var targetId = _editingItem.Id;

        for (int i = 0; i < array.Count; i++)
        {
            if (array[i] is JsonObject obj && obj[idField]?.GetValue<string>() == targetId)
            {
                array[i] = JsonHelper.DeepClone(_editData);
                break;
            }
        }

        JsonHelper.SaveFile(_editingItem.FilePath, wrapper);
    }

    private async Task RefreshListKeepSelectionAsync()
    {
        var selectedId = _editingItem?.Id;
        _suppressSelectionChange = true;

        await _viewModel.RefreshAsync();
        UpdateStatus();

        // Restore selection
        if (selectedId is not null)
        {
            var match = _viewModel.Items.FirstOrDefault(i => i.Id == selectedId);
            if (match is not null)
            {
                ItemsGrid.SelectedItem = match;
                _editingItem = match;
                _editData = JsonHelper.DeepClone(match.Data)?.AsObject();
            }
        }

        _suppressSelectionChange = false;
    }

    private void OnDetailRevertClick(object sender, RoutedEventArgs e)
    {
        if (_editingItem is not null)
        {
            LoadDetailPanel(_editingItem);
        }
    }

    private void OnDetailOpenFullClick(object sender, RoutedEventArgs e)
    {
        // Check unsaved changes
        if (_hasInlineChanges)
        {
            var result = MessageBox.Show(
                "未保存の変更があります。保存してから全画面エディタを開きますか？",
                "確認",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
                SaveInlineChanges();
            else if (result == MessageBoxResult.Cancel)
                return;
        }

        if (ItemsGrid.SelectedItem is CatalogItemRow item)
        {
            EditRequested?.Invoke(item);
        }
    }

    // ─── Existing Events ───────────────────────────────────────────

    private void OnItemDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsGrid.SelectedItem is CatalogItemRow item)
        {
            // Check unsaved inline changes
            if (_hasInlineChanges)
            {
                var result = MessageBox.Show(
                    "未保存の変更があります。保存してからエディタを開きますか？",
                    "確認",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                    SaveInlineChanges();
                else if (result == MessageBoxResult.Cancel)
                    return;
            }

            EditRequested?.Invoke(item);
        }
    }

    private void OnCreateClick(object sender, RoutedEventArgs e)
    {
        CreateRequested?.Invoke();
    }

    private void OnContextOpenClick(object sender, RoutedEventArgs e)
    {
        if (ItemsGrid.SelectedItem is CatalogItemRow item)
            EditRequested?.Invoke(item);
    }

    private async void OnDuplicateClick(object sender, RoutedEventArgs e)
    {
        if (_schema is null || ItemsGrid.SelectedItem is not CatalogItemRow item) return;

        var clone = JsonHelper.DeepClone(item.Data)?.AsObject();
        if (clone is null) return;

        // Modify ID
        var oldId = clone[_schema.IdField]?.GetValue<string>() ?? "";
        var newId = oldId + "_copy";
        clone[_schema.IdField] = newId;

        // Modify name
        if (clone[_schema.NameField] is not null)
        {
            var oldName = clone[_schema.NameField]?.GetValue<string>() ?? "";
            clone[_schema.NameField] = oldName + " (Copy)";
        }

        try
        {
            if (_schema.IsArrayWrapper && _schema.ArrayWrapperProperty is not null)
            {
                var root = JsonHelper.ParseFile(item.FilePath);
                if (root is JsonObject wrapper && wrapper[_schema.ArrayWrapperProperty] is JsonArray array)
                {
                    array.Add(clone);
                    JsonHelper.SaveFile(item.FilePath, wrapper);
                }
            }
            else
            {
                var dir = Path.GetDirectoryName(item.FilePath)!;
                var newPath = Path.Combine(dir, $"{newId}.json");
                JsonHelper.SaveFile(newPath, clone);
            }

            _logger.Info("CatalogList", $"Duplicated: {oldId} → {newId}");
            await _viewModel.RefreshAsync();
            UpdateStatus();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"複製エラー: {ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        HideDetailPanel();
        await _viewModel.RefreshAsync();
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        CountText.Text = _viewModel.SearchText.Length > 0
            ? $"{_viewModel.FilteredCount} / {_viewModel.TotalCount} 件"
            : $"{_viewModel.TotalCount} 件";
        StatusText.Text = $"合計 {_viewModel.TotalCount} 件";
    }
}
