namespace NeastCatalogEditor.Schemas.Definitions;

public static class BattleCharacterStatusSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "BattleCharacterStatus",
        DisplayName = "バトルステータス",
        CatalogSubPath = "Features/Battle/Catalog/BattleCharacterStatus",
        IdField = "characterId",
        NameField = "characterName",
        GroupName = "バトル",
        IconGlyph = "\uE8CB",
        Fields =
        [
            new() { JsonPropertyName = "characterId", DisplayName = "キャラID", Type = FieldType.String, IsRequired = true, IsId = true, ReferenceCategory = "Characters", ListColumnWidth = 120 },
            new() { JsonPropertyName = "characterName", DisplayName = "キャラ名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "baseHP", DisplayName = "基礎HP", Type = FieldType.Int, MinValue = 1, ListColumnWidth = 70 },
            new() { JsonPropertyName = "baseATK", DisplayName = "基礎ATK", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 70 },
            new() { JsonPropertyName = "baseDEF", DisplayName = "基礎DEF", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 70 },
            new() { JsonPropertyName = "baseMP", DisplayName = "基礎MP", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 70 },
            new() { JsonPropertyName = "baseSPD", DisplayName = "基礎SPD", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 70 },
            new() { JsonPropertyName = "maxLevel", DisplayName = "最大Lv", Type = FieldType.Int, MinValue = 1, ListColumnWidth = 60 },
            new() { JsonPropertyName = "expMultiplier", DisplayName = "経験値倍率", Type = FieldType.Float, MinValue = 0, ShowInList = false },
            new()
            {
                JsonPropertyName = "sprites", DisplayName = "スプライト一覧", Type = FieldType.Array, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "spriteName", DisplayName = "スプライト名", Type = FieldType.String },
                    new() { JsonPropertyName = "spriteId", DisplayName = "スプライトID", Type = FieldType.String },
                    new() { JsonPropertyName = "unlockType", DisplayName = "解放条件", Type = FieldType.Enum, EnumValues = ["Default", "Affection", "Story", "Quest"] },
                    new() { JsonPropertyName = "unlockValue", DisplayName = "解放値", Type = FieldType.Int, MinValue = 0 },
                    new() { JsonPropertyName = "unlockId", DisplayName = "解放ID", Type = FieldType.String },
                ]
            },
            new() { JsonPropertyName = "randomDialogues", DisplayName = "ランダム台詞", Type = FieldType.StringArray, ShowInList = false },
        ]
    };
}
