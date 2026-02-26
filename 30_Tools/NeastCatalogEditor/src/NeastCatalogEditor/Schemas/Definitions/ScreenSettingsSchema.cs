namespace NeastCatalogEditor.Schemas.Definitions;

public static class ScreenSettingsSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "ScreenSettings",
        DisplayName = "画面設定",
        CatalogSubPath = "Features",  // Scanned from Features/*/Catalog/ScreenSettings/
        IdField = "sceneId",
        NameField = "displayName",
        GroupName = "基本",
        IconGlyph = "\uE770",
        Fields =
        [
            new() { JsonPropertyName = "sceneId", DisplayName = "シーンID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "displayName", DisplayName = "表示名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 120 },
            new() { JsonPropertyName = "headerTitle", DisplayName = "ヘッダー", Type = FieldType.String, ListColumnWidth = 100 },
            new() { JsonPropertyName = "description", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "bgmFileName", DisplayName = "BGMファイル名", Type = FieldType.AudioFile, AudioSubDirectory = "BGM", ListColumnWidth = 200 },
            new() { JsonPropertyName = "bgmVolume", DisplayName = "BGM音量", Type = FieldType.Float, MinValue = 0, MaxValue = 1, ShowInList = false },
            new() { JsonPropertyName = "fadeBgm", DisplayName = "BGMフェード", Type = FieldType.Bool, ShowInList = false },
            new() { JsonPropertyName = "showSeFileName", DisplayName = "表示SE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "backgroundFileName", DisplayName = "背景画像", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "backgroundVideoFileName", DisplayName = "背景動画", Type = FieldType.String, ShowInList = false },
            new() { JsonPropertyName = "loopBackgroundVideo", DisplayName = "動画ループ", Type = FieldType.Bool, ShowInList = false },
            new() { JsonPropertyName = "buttonClickSeFileName", DisplayName = "決定SE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "buttonHoverSeFileName", DisplayName = "ホバーSE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "buttonCancelSeFileName", DisplayName = "キャンセルSE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "buttonErrorSeFileName", DisplayName = "エラーSE", Type = FieldType.AudioFile, AudioSubDirectory = "SE", ShowInList = false },
            new() { JsonPropertyName = "uiTextKey", DisplayName = "UIテキストキー", Type = FieldType.String, ShowInList = false },
        ]
    };
}
