namespace NeastCatalogEditor.Schemas.Definitions;

public static class ScenarioSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Scenarios",
        DisplayName = "シナリオ",
        CatalogSubPath = "Features/Story/Catalog/Scenarios",
        IdField = "scenarioId",
        NameField = "scenarioId",
        GroupName = "基本",
        IconGlyph = "\uE8A4",
        IsReadOnly = true,
        Fields =
        [
            new() { JsonPropertyName = "scenarioId", DisplayName = "シナリオID", Type = FieldType.String, IsRequired = true, IsId = true, IsReadOnly = true, ListColumnWidth = 200 },
            new() { JsonPropertyName = "bgm", DisplayName = "BGM", Type = FieldType.String, IsReadOnly = true, ListColumnWidth = 140 },
            new() { JsonPropertyName = "background", DisplayName = "背景", Type = FieldType.String, IsReadOnly = true, ListColumnWidth = 140 },
            new()
            {
                JsonPropertyName = "messages", DisplayName = "メッセージ", Type = FieldType.Array, IsReadOnly = true, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "messageId", DisplayName = "メッセージID", Type = FieldType.String },
                    new() { JsonPropertyName = "speakerName", DisplayName = "話者名", Type = FieldType.String },
                    new() { JsonPropertyName = "text", DisplayName = "テキスト", Type = FieldType.String },
                ]
            },
        ]
    };
}
