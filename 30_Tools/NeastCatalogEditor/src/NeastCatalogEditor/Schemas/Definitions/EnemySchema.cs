namespace NeastCatalogEditor.Schemas.Definitions;

public static class EnemySchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Enemies",
        DisplayName = "敵データ",
        CatalogSubPath = "Features/Battle/Catalog/Enemies",
        IdField = "enemyId",
        NameField = "enemyName",
        GroupName = "バトル",
        IconGlyph = "\uE945",
        IsArrayWrapper = true,
        ArrayWrapperProperty = "enemies",
        Fields =
        [
            new() { JsonPropertyName = "enemyId", DisplayName = "敵ID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 140 },
            new() { JsonPropertyName = "enemyName", DisplayName = "敵名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 140 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "spritePath", DisplayName = "スプライトパス", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "hp", DisplayName = "HP", Type = FieldType.Int, MinValue = 1, ListColumnWidth = 60 },
            new() { JsonPropertyName = "mp", DisplayName = "MP", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 60 },
            new() { JsonPropertyName = "atk", DisplayName = "ATK", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 60 },
            new() { JsonPropertyName = "def", DisplayName = "DEF", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 60 },
            new() { JsonPropertyName = "spd", DisplayName = "SPD", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 60 },
            new() { JsonPropertyName = "aiPattern", DisplayName = "AIパターン", Type = FieldType.Enum, EnumValues = ["Aggressive", "Defensive", "Balanced", "Smart", "Boss"], ListColumnWidth = 100 },
            new() { JsonPropertyName = "useBossEffects", DisplayName = "ボス演出", Type = FieldType.Bool, ShowInList = false },
            new() { JsonPropertyName = "skill1EffectId", DisplayName = "スキル1エフェクト", Type = FieldType.String, ReferenceCategory = "Effects", ShowInList = false },
            new() { JsonPropertyName = "skill2EffectId", DisplayName = "スキル2エフェクト", Type = FieldType.String, ReferenceCategory = "Effects", ShowInList = false },
            new() { JsonPropertyName = "skill3EffectId", DisplayName = "スキル3エフェクト", Type = FieldType.String, ReferenceCategory = "Effects", ShowInList = false },
            new() { JsonPropertyName = "skill4EffectId", DisplayName = "スキル4エフェクト", Type = FieldType.String, ReferenceCategory = "Effects", ShowInList = false },
            new() { JsonPropertyName = "skill5EffectId", DisplayName = "スキル5エフェクト", Type = FieldType.String, ReferenceCategory = "Effects", ShowInList = false },
            new() { JsonPropertyName = "skillUseRate", DisplayName = "スキル使用率", Type = FieldType.Int, MinValue = 0, MaxValue = 100, ListColumnWidth = 80 },
            new() { JsonPropertyName = "hpThreshold", DisplayName = "HP閾値", Type = FieldType.Int, MinValue = 0, MaxValue = 100, ShowInList = false },
            new() { JsonPropertyName = "expReward", DisplayName = "経験値報酬", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "bellReward", DisplayName = "ベル報酬", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "affectionReward", DisplayName = "好感度報酬", Type = FieldType.Int, MinValue = 0, ShowInList = false },
        ]
    };
}
