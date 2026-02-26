namespace NeastCatalogEditor.Schemas.Definitions;

public static class SpellSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Spells",
        DisplayName = "スペル",
        CatalogSubPath = "Features/Battle/Catalog/Spells",
        IdField = "spellId",
        NameField = "name",
        GroupName = "バトル",
        IconGlyph = "\uE945",
        IsArrayWrapper = true,
        ArrayWrapperProperty = "spells",
        Fields =
        [
            new() { JsonPropertyName = "spellId", DisplayName = "スペルID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 200 },
            new() { JsonPropertyName = "name", DisplayName = "スペル名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 140 },
            new() { JsonPropertyName = "mpCost", DisplayName = "MP消費", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 70 },
            new() { JsonPropertyName = "tier", DisplayName = "Tier", Type = FieldType.Int, MinValue = 0, MaxValue = 5, ListColumnWidth = 50 },
            new() { JsonPropertyName = "targetType", DisplayName = "ターゲット", Type = FieldType.Enum,
                EnumValues = ["SingleEnemy", "AllEnemies", "Self", "SingleAlly", "AllAllies"], ListColumnWidth = 100 },
        ]
    };
}
