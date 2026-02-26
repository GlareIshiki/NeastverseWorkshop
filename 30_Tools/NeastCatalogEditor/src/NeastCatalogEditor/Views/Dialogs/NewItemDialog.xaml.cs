using System.Windows;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.Views.Dialogs;

public partial class NewItemDialog : Window
{
    private readonly CatalogSchemaDefinition _schema;
    private readonly CatalogFileService _fileService;

    public string? CreatedId { get; private set; }

    public NewItemDialog(CatalogSchemaDefinition schema)
    {
        _schema = schema;
        _fileService = App.GetService<CatalogFileService>();
        InitializeComponent();

        CategoryText.Text = schema.DisplayName;
    }

    private void OnCreateClick(object sender, RoutedEventArgs e)
    {
        var id = IdTextBox.Text.Trim();

        if (string.IsNullOrEmpty(id))
        {
            ShowError("IDを入力してください");
            return;
        }

        // Check for invalid characters
        if (id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            ShowError("IDにファイル名として使えない文字が含まれています");
            return;
        }

        // Check for duplicates
        var existing = _fileService.LoadAll(_schema);
        if (existing.Any(item => item.Data[_schema.IdField]?.GetValue<string>() == id))
        {
            ShowError($"ID '{id}' は既に存在します");
            return;
        }

        CreatedId = id;
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
