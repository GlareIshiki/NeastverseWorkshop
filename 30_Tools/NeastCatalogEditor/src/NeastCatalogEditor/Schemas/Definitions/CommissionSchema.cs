namespace NeastCatalogEditor.Schemas.Definitions;

public static class CommissionSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Commissions",
        DisplayName = "委託書",
        CatalogSubPath = "Features/Commission/Catalog",
        IdField = "commissionId",
        NameField = "commissionName",
        GroupName = "システム",
        IconGlyph = "\uE9D5",
        Fields =
        [
            new() { JsonPropertyName = "commissionId", DisplayName = "委託書ID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 200 },
            new() { JsonPropertyName = "commissionName", DisplayName = "委託名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "requiredTime", DisplayName = "所要時間(秒)", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 100 },
            new() { JsonPropertyName = "requiredCharacters", DisplayName = "必要人数", Type = FieldType.Int, MinValue = 1, ListColumnWidth = 80 },
            new() { JsonPropertyName = "staminaCost", DisplayName = "スタミナ", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "unlockCondition", DisplayName = "解放条件", Type = FieldType.Int, MinValue = 0, ShowInList = false },
            new() { JsonPropertyName = "category", DisplayName = "カテゴリ", Type = FieldType.Enum, EnumValues = ["Normal", "Urgent", "Special"], ListColumnWidth = 80 },
            new()
            {
                JsonPropertyName = "rewards", DisplayName = "報酬", Type = FieldType.Array, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "type", DisplayName = "種別", Type = FieldType.Enum, EnumValues = ["Bell", "CharacterExp", "Item", "Affection"] },
                    new() { JsonPropertyName = "itemId", DisplayName = "アイテムID", Type = FieldType.String, ReferenceCategory = "Items" },
                    new() { JsonPropertyName = "amount", DisplayName = "数量", Type = FieldType.Int, MinValue = 0 },
                    new() { JsonPropertyName = "probability", DisplayName = "確率(%)", Type = FieldType.Int, MinValue = 0, MaxValue = 100 },
                ]
            },
        ]
    };
}
