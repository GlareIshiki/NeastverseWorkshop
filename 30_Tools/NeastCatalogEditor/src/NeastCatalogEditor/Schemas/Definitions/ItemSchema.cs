namespace NeastCatalogEditor.Schemas.Definitions;

public static class ItemSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Items",
        DisplayName = "アイテム",
        CatalogSubPath = "Features/Item/Catalog",
        IdField = "itemId",
        NameField = "itemName",
        GroupName = "基本",
        IconGlyph = "\uE8F1",
        Fields =
        [
            new() { JsonPropertyName = "itemId", DisplayName = "アイテムID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 140 },
            new() { JsonPropertyName = "itemName", DisplayName = "アイテム名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ListColumnWidth = 200 },
            new() { JsonPropertyName = "itemType", DisplayName = "種別", Type = FieldType.Enum, EnumValues = ["ExpItem", "AffectionItem", "Consumable", "Key"], ListColumnWidth = 100 },
            new() { JsonPropertyName = "iconId", DisplayName = "アイコンID", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "expValue", DisplayName = "経験値", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "affectionValue", DisplayName = "好感度値", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "buyPrice", DisplayName = "購入価格", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "initialCount", DisplayName = "初期所持数", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
        ]
    };
}
