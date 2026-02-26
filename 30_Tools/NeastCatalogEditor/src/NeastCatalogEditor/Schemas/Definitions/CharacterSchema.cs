namespace NeastCatalogEditor.Schemas.Definitions;

public static class CharacterSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Characters",
        DisplayName = "キャラクター",
        CatalogSubPath = "Features/Character/Catalog/BasicData",
        IdField = "characterId",
        NameField = "characterName",
        GroupName = "基本",
        IconGlyph = "\uE77B",
        Fields =
        [
            new() { JsonPropertyName = "characterId", DisplayName = "キャラID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "characterName", DisplayName = "キャラ名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "aliases", DisplayName = "別名", Type = FieldType.StringArray, ShowInList = false },
            new() { JsonPropertyName = "characterSpriteId", DisplayName = "スプライトID", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "characterIconId", DisplayName = "アイコンID", Type = FieldType.String, ShowInList = false },
            new()
            {
                JsonPropertyName = "nameBackgroundColor", DisplayName = "名前背景色", Type = FieldType.Color, ShowInList = false,
                ObjectFields =
                [
                    new() { JsonPropertyName = "r", DisplayName = "R", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "g", DisplayName = "G", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "b", DisplayName = "B", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "a", DisplayName = "A", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                ]
            },
            new()
            {
                JsonPropertyName = "nameTextColor", DisplayName = "名前文字色", Type = FieldType.Color, ShowInList = false,
                ObjectFields =
                [
                    new() { JsonPropertyName = "r", DisplayName = "R", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "g", DisplayName = "G", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "b", DisplayName = "B", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                    new() { JsonPropertyName = "a", DisplayName = "A", Type = FieldType.Float, MinValue = 0, MaxValue = 1 },
                ]
            },
            new() { JsonPropertyName = "voicePitch", DisplayName = "ボイスピッチ", Type = FieldType.Float, MinValue = 0.5, MaxValue = 2.0, ListColumnWidth = 100 },
            new() { JsonPropertyName = "textBeepSoundId", DisplayName = "テキストSE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "enterAnimation", DisplayName = "登場アニメ", Type = FieldType.Enum, EnumValues = ["FadeIn", "SlideIn", "None"], ShowInList = false },
            new() { JsonPropertyName = "exitAnimation", DisplayName = "退場アニメ", Type = FieldType.Enum, EnumValues = ["FadeOut", "SlideOut", "None"], ShowInList = false },
            new() { JsonPropertyName = "animationDuration", DisplayName = "アニメ時間", Type = FieldType.Float, MinValue = 0, MaxValue = 5, ShowInList = false },
        ]
    };
}
