namespace NeastCatalogEditor.Schemas.Definitions;

public static class ChapterSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Chapters",
        DisplayName = "章",
        CatalogSubPath = "Features/Map/Catalog/Chapters",
        IdField = "chapterId",
        NameField = "chapterTitle",
        GroupName = "マップ",
        IconGlyph = "\uE736",
        Fields =
        [
            new() { JsonPropertyName = "chapterId", DisplayName = "章ID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "chapterTitle", DisplayName = "章タイトル", Type = FieldType.String, IsRequired = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "chapterSubtitle", DisplayName = "サブタイトル", Type = FieldType.String, ListColumnWidth = 160 },
            new() { JsonPropertyName = "chapterImageId", DisplayName = "章画像ID", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "isLocked", DisplayName = "ロック", Type = FieldType.Bool, ListColumnWidth = 60 },
            new() { JsonPropertyName = "sortOrder", DisplayName = "表示順", Type = FieldType.Int, ListColumnWidth = 60 },
            new() { JsonPropertyName = "areaIds", DisplayName = "エリアID一覧", Type = FieldType.StringArray, ShowInList = false },
            new() { JsonPropertyName = "worldMapBackgroundId", DisplayName = "ワールドマップ背景", Type = FieldType.String, ShowInList = false },
        ]
    };
}
