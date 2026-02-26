namespace NeastCatalogEditor.Schemas.Definitions;

public static class AreaSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Areas",
        DisplayName = "エリア",
        CatalogSubPath = "Features/Map/Catalog/Areas",
        IdField = "areaId",
        NameField = "areaName",
        GroupName = "マップ",
        IconGlyph = "\uE909",
        Fields =
        [
            new() { JsonPropertyName = "areaId", DisplayName = "エリアID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "areaName", DisplayName = "エリア名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "areaDescription", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "chapterId", DisplayName = "章ID", Type = FieldType.IdReference, ReferenceCategory = "Chapters", ListColumnWidth = 120 },
            new() { JsonPropertyName = "worldMapIconId", DisplayName = "マップアイコン", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "worldMapPositionX", DisplayName = "マップX", Type = FieldType.Float, MinValue = 0, MaxValue = 1, ShowInList = false },
            new() { JsonPropertyName = "worldMapPositionY", DisplayName = "マップY", Type = FieldType.Float, MinValue = 0, MaxValue = 1, ShowInList = false },
            new() { JsonPropertyName = "sortOrder", DisplayName = "表示順", Type = FieldType.Int, ListColumnWidth = 60 },
            new() { JsonPropertyName = "areaMapBackgroundId", DisplayName = "エリアマップ背景", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "questIds", DisplayName = "クエストID一覧", Type = FieldType.StringArray, ShowInList = false },
            new() { JsonPropertyName = "isUnlockedByDefault", DisplayName = "初期解放", Type = FieldType.Bool, ListColumnWidth = 80 },
            new() { JsonPropertyName = "prerequisiteAreaId", DisplayName = "前提エリア", Type = FieldType.IdReference, ReferenceCategory = "Areas", ShowInList = false },
        ]
    };
}
