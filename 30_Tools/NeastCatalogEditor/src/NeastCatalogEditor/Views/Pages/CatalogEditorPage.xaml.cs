using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;
using NeastCatalogEditor.ViewModels;

namespace NeastCatalogEditor.Views.Pages;

public partial class CatalogEditorPage : Page
{
    private readonly CatalogEditorViewModel _viewModel;
    private readonly CatalogSchemaDefinition _schema;

    public event Action? BackRequested;
    public event Action? SaveCompleted;

    // Constructor for editing existing item
    public CatalogEditorPage(CatalogSchemaDefinition schema, string filePath, JsonObject data)
    {
        _schema = schema;
        _viewModel = App.GetService<CatalogEditorViewModel>();
        DataContext = _viewModel;
        InitializeComponent();

        _viewModel.LoadItem(schema, filePath, data);
        WireEvents();
        Loaded += OnLoaded;
    }

    // Constructor for new item
    public CatalogEditorPage(CatalogSchemaDefinition schema)
    {
        _schema = schema;
        _viewModel = App.GetService<CatalogEditorViewModel>();
        DataContext = _viewModel;
        InitializeComponent();

        _viewModel.LoadNewItem(schema);
        WireEvents();
        Loaded += OnLoaded;
    }

    private void WireEvents()
    {
        _viewModel.OnSaveCompleted += () => SaveCompleted?.Invoke();
        _viewModel.OnBackRequested += () => BackRequested?.Invoke();
        _viewModel.OnFormRebuildRequired += BuildForm;
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(_viewModel.HasChanges))
                UpdateChangeIndicator();
            if (e.PropertyName == nameof(_viewModel.StatusMessage))
                StatusText.Text = _viewModel.StatusMessage;
            if (e.PropertyName == nameof(_viewModel.ValidationErrors))
                UpdateValidationPanel();
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        EditorTitle.Text = $"{_schema.DisplayName} - {(_viewModel.ItemId.Length > 0 ? _viewModel.ItemId : "新規")}";
        EditorSubtitle.Text = _viewModel.FilePath.Length > 0 ? _viewModel.FilePath : "新規作成";
        BuildForm();
        UpdateValidationPanel();
    }

    private void BuildForm()
    {
        FormPanel.Children.Clear();
        if (_viewModel.EditData is null) return;

        foreach (var field in _schema.Fields)
        {
            var control = FormBuilder.CreateControl(field, _viewModel.EditData, (name, value) =>
            {
                _viewModel.UpdateField(name, value);
            });

            if (control is not null)
            {
                FormPanel.Children.Add(control);
            }
        }
    }

    private void UpdateChangeIndicator()
    {
        ChangeIndicator.Visibility = _viewModel.HasChanges ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateValidationPanel()
    {
        var errors = _viewModel.ValidationErrors;
        if (errors.Count == 0)
        {
            ValidationPanel.Visibility = Visibility.Collapsed;
            return;
        }

        ValidationPanel.Visibility = Visibility.Visible;
        ValidationHeader.Text = $"バリデーションエラー: {errors.Count} 件";
        ValidationList.Children.Clear();

        foreach (var error in errors)
        {
            var row = new TextBlock
            {
                Text = $"  {error.FieldName}: {error.Message}",
                FontSize = 12,
                Foreground = error.Severity == ValidationSeverity.Error
                    ? (Brush)Application.Current.FindResource("NeastError")
                    : (Brush)Application.Current.FindResource("NeastWarning"),
                Margin = new Thickness(0, 1, 0, 1),
            };
            ValidationList.Children.Add(row);
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
    private void OnSaveClick(object sender, RoutedEventArgs e) => _viewModel.SaveCommand.Execute(null);
    private void OnRevertClick(object sender, RoutedEventArgs e) => _viewModel.RevertCommand.Execute(null);
    private void OnUndoClick(object sender, RoutedEventArgs e) => _viewModel.UndoCommand.Execute(null);
    private void OnRedoClick(object sender, RoutedEventArgs e) => _viewModel.RedoCommand.Execute(null);
}
