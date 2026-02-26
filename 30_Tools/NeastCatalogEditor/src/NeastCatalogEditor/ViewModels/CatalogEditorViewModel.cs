using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Schemas;
using NeastCatalogEditor.Services;

namespace NeastCatalogEditor.ViewModels;

public partial class CatalogEditorViewModel : ObservableObject
{
    private readonly CatalogFileService _fileService;
    private readonly UndoRedoService _undoRedo;
    private readonly ValidationService _validationService;
    private JsonObject? _originalData;

    [ObservableProperty]
    private CatalogSchemaDefinition? _schema;

    [ObservableProperty]
    private string _filePath = "";

    [ObservableProperty]
    private string _itemId = "";

    [ObservableProperty]
    private string _itemName = "";

    [ObservableProperty]
    private bool _hasChanges;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private JsonObject? _editData;

    [ObservableProperty]
    private List<ValidationError> _validationErrors = [];

    public event Action? OnSaveCompleted;
    public event Action? OnBackRequested;
    public event Action? OnFormRebuildRequired;

    public bool CanUndo => _undoRedo.CanUndo;
    public bool CanRedo => _undoRedo.CanRedo;

    public CatalogEditorViewModel(CatalogFileService fileService, UndoRedoService undoRedo, ValidationService validationService)
    {
        _fileService = fileService;
        _undoRedo = undoRedo;
        _validationService = validationService;
        _undoRedo.StateChanged += () =>
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
        };
    }

    public void LoadItem(CatalogSchemaDefinition schema, string filePath, JsonObject data)
    {
        Schema = schema;
        FilePath = filePath;
        _originalData = data;
        EditData = JsonHelper.DeepClone(data)?.AsObject();
        _undoRedo.Clear();

        if (EditData is not null)
        {
            ItemId = EditData[schema.IdField]?.GetValue<string>() ?? "";
            ItemName = EditData[schema.NameField]?.GetValue<string>() ?? "";
        }

        HasChanges = false;
        StatusMessage = "";
        Validate();
    }

    public void LoadNewItem(CatalogSchemaDefinition schema)
    {
        Schema = schema;
        FilePath = "";
        _originalData = null;
        _undoRedo.Clear();

        var obj = new JsonObject();
        foreach (var field in schema.Fields)
        {
            if (field.DefaultValue is not null)
                obj[field.JsonPropertyName] = JsonValue.Create(field.DefaultValue);
            else
                obj[field.JsonPropertyName] = GetDefaultForType(field.Type);
        }

        EditData = obj;
        ItemId = "";
        ItemName = "";
        HasChanges = true;
        StatusMessage = "新規作成";
        ValidationErrors = [];
    }

    public void UpdateField(string propertyName, JsonNode? value)
    {
        if (EditData is null || Schema is null) return;

        // Record for undo
        var oldValue = EditData[propertyName];
        _undoRedo.RecordChange(propertyName, oldValue, value);

        EditData[propertyName] = value;
        HasChanges = true;

        if (propertyName == Schema.IdField)
            ItemId = value?.GetValue<string>() ?? "";
        if (propertyName == Schema.NameField)
            ItemName = value?.GetValue<string>() ?? "";
    }

    [RelayCommand]
    private void Undo()
    {
        if (EditData is null) return;
        var entry = _undoRedo.Undo();
        if (entry is null) return;

        EditData[entry.FieldName] = entry.OldValue is not null ? JsonNode.Parse(entry.OldValue.ToJsonString()) : null;
        HasChanges = true;

        if (Schema is not null)
        {
            if (entry.FieldName == Schema.IdField)
                ItemId = EditData[Schema.IdField]?.GetValue<string>() ?? "";
            if (entry.FieldName == Schema.NameField)
                ItemName = EditData[Schema.NameField]?.GetValue<string>() ?? "";
        }

        StatusMessage = "元に戻しました";
        OnFormRebuildRequired?.Invoke();
    }

    [RelayCommand]
    private void Redo()
    {
        if (EditData is null) return;
        var entry = _undoRedo.Redo();
        if (entry is null) return;

        EditData[entry.FieldName] = entry.NewValue is not null ? JsonNode.Parse(entry.NewValue.ToJsonString()) : null;
        HasChanges = true;

        if (Schema is not null)
        {
            if (entry.FieldName == Schema.IdField)
                ItemId = EditData[Schema.IdField]?.GetValue<string>() ?? "";
            if (entry.FieldName == Schema.NameField)
                ItemName = EditData[Schema.NameField]?.GetValue<string>() ?? "";
        }

        StatusMessage = "やり直しました";
        OnFormRebuildRequired?.Invoke();
    }

    [RelayCommand]
    private void Save()
    {
        if (EditData is null || Schema is null) return;

        try
        {
            if (string.IsNullOrEmpty(FilePath))
            {
                // New item
                var id = EditData[Schema.IdField]?.GetValue<string>() ?? "new_item";
                var dir = _fileService.GetCatalogDirectory(Schema);
                Directory.CreateDirectory(dir);
                FilePath = Path.Combine(dir, $"{id}.json");
            }

            _fileService.SaveItem(FilePath, EditData);
            _originalData = JsonHelper.DeepClone(EditData)?.AsObject();
            HasChanges = false;
            StatusMessage = $"保存完了: {Path.GetFileName(FilePath)}";
            Validate();
            OnSaveCompleted?.Invoke();
        }
        catch (Exception ex)
        {
            StatusMessage = $"保存エラー: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Revert()
    {
        if (_originalData is not null && Schema is not null)
        {
            LoadItem(Schema, FilePath, _originalData);
            StatusMessage = "変更を元に戻しました";
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        OnBackRequested?.Invoke();
    }

    private void Validate()
    {
        if (EditData is null || Schema is null)
        {
            ValidationErrors = [];
            return;
        }
        ValidationErrors = _validationService.ValidateItem(Schema, EditData, ItemId);
    }

    private static JsonNode? GetDefaultForType(FieldType type) => type switch
    {
        FieldType.String or FieldType.TextArea or FieldType.FilePath or FieldType.IdReference => "",
        FieldType.Int => 0,
        FieldType.Float => 0.0,
        FieldType.Bool => false,
        FieldType.Enum => "",
        FieldType.Array or FieldType.StringArray => new JsonArray(),
        FieldType.Object or FieldType.Color => new JsonObject(),
        _ => null,
    };
}
