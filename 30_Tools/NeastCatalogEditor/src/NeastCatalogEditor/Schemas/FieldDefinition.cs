namespace NeastCatalogEditor.Schemas;

public class FieldDefinition
{
    public required string JsonPropertyName { get; init; }
    public required string DisplayName { get; init; }
    public required FieldType Type { get; init; }
    public bool IsRequired { get; init; }
    public bool IsId { get; init; }
    public bool IsReadOnly { get; init; }
    public object? DefaultValue { get; init; }
    public string[]? EnumValues { get; init; }
    public double? MinValue { get; init; }
    public double? MaxValue { get; init; }
    public string? ReferenceCategory { get; init; }
    public string? ReferenceIdField { get; init; }
    public FieldDefinition[]? ArrayItemFields { get; init; }
    public FieldDefinition[]? ObjectFields { get; init; }
    public bool ShowInList { get; init; } = true;
    public int ListColumnWidth { get; init; } = 120;
    public string? Description { get; init; }
    public string? AudioSubDirectory { get; init; }
}
