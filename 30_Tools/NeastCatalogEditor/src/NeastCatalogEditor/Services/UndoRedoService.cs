using System.Text.Json.Nodes;
using NeastCatalogEditor.Helpers;

namespace NeastCatalogEditor.Services;

public record UndoEntry(string FieldName, JsonNode? OldValue, JsonNode? NewValue);

public class UndoRedoService
{
    private readonly Stack<UndoEntry> _undoStack = new();
    private readonly Stack<UndoEntry> _redoStack = new();
    private bool _isApplying;

    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    public event Action? StateChanged;

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        StateChanged?.Invoke();
    }

    /// <summary>
    /// Record a field change for undo/redo. Call before applying the change.
    /// </summary>
    public void RecordChange(string fieldName, JsonNode? oldValue, JsonNode? newValue)
    {
        if (_isApplying) return;

        _undoStack.Push(new UndoEntry(fieldName, JsonHelper.DeepClone(oldValue), JsonHelper.DeepClone(newValue)));
        _redoStack.Clear();
        StateChanged?.Invoke();
    }

    /// <summary>
    /// Undo: returns the entry to revert. Caller should apply OldValue to the field.
    /// </summary>
    public UndoEntry? Undo()
    {
        if (_undoStack.Count == 0) return null;

        _isApplying = true;
        var entry = _undoStack.Pop();
        _redoStack.Push(entry);
        _isApplying = false;

        StateChanged?.Invoke();
        return entry;
    }

    /// <summary>
    /// Redo: returns the entry to reapply. Caller should apply NewValue to the field.
    /// </summary>
    public UndoEntry? Redo()
    {
        if (_redoStack.Count == 0) return null;

        _isApplying = true;
        var entry = _redoStack.Pop();
        _undoStack.Push(entry);
        _isApplying = false;

        StateChanged?.Invoke();
        return entry;
    }
}
