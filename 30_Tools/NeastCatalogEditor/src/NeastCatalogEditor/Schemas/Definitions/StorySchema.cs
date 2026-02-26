namespace NeastCatalogEditor.Schemas.Definitions;

public static class StorySchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Stories",
        DisplayName = "ストーリー",
        CatalogSubPath = "Features/Story/Catalog/Stories",
        IdField = "storyId",
        NameField = "storyTitle",
        GroupName = "基本",
        IconGlyph = "\uE82D",
        Fields =
        [
            new() { JsonPropertyName = "storyId", DisplayName = "ストーリーID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 200 },
            new() { JsonPropertyName = "storyTitle", DisplayName = "タイトル", Type = FieldType.String, IsRequired = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "isMainStory", DisplayName = "メインストーリー", Type = FieldType.Bool, ListColumnWidth = 100 },
            new() { JsonPropertyName = "characterId", DisplayName = "キャラID", Type = FieldType.IdReference, ReferenceCategory = "Characters", ListColumnWidth = 100 },
            new() { JsonPropertyName = "scenarioId", DisplayName = "シナリオID", Type = FieldType.String, ListColumnWidth = 200 },
            new() { JsonPropertyName = "unlockType", DisplayName = "解放条件", Type = FieldType.Enum, EnumValues = ["Affection", "Story", "Quest", "Default"], ListColumnWidth = 80 },
            new() { JsonPropertyName = "unlockValue", DisplayName = "解放値", Type = FieldType.Int, MinValue = 0, ShowInList = false },
            new() { JsonPropertyName = "unlockFlag", DisplayName = "解放フラグ", Type = FieldType.String, ShowInList = false },
        ]
    };
}
