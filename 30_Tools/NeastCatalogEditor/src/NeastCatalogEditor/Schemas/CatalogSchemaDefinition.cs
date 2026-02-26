namespace NeastCatalogEditor.Schemas;

public class CatalogSchemaDefinition
{
    public required string CategoryName { get; init; }
    public required string DisplayName { get; init; }
    public required string CatalogSubPath { get; init; }
    public required string IdField { get; init; }
    public required string NameField { get; init; }
    public required FieldDefinition[] Fields { get; init; }
    public bool IsArrayWrapper { get; init; }
    public string? ArrayWrapperProperty { get; init; }
    public bool IsReadOnly { get; init; }
    public string? GroupName { get; init; }
    public string? IconGlyph { get; init; }
}
