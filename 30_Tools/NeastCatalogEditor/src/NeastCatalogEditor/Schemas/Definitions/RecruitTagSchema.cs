namespace NeastCatalogEditor.Schemas.Definitions;

public static class RecruitTagSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "RecruitTags",
        DisplayName = "発掘タグ",
        CatalogSubPath = "Features/Recruitment/Catalog",
        IdField = "tagId",
        NameField = "tagName",
        GroupName = "システム",
        IconGlyph = "\uE8EC",
        Fields =
        [
            new() { JsonPropertyName = "tagId", DisplayName = "タグID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "tagName", DisplayName = "タグ名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "category", DisplayName = "カテゴリ", Type = FieldType.Enum, EnumValues = ["Class", "Element", "Rarity", "Special"], ListColumnWidth = 100 },
            new() { JsonPropertyName = "rarity", DisplayName = "レアリティ", Type = FieldType.Int, MinValue = 1, MaxValue = 5, ListColumnWidth = 80 },
        ]
    };
}
