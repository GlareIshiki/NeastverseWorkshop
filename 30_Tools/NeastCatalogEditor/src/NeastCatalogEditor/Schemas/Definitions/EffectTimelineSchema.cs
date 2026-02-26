namespace NeastCatalogEditor.Schemas.Definitions;

public static class EffectTimelineSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Effects",
        DisplayName = "エフェクト",
        CatalogSubPath = "Features/Battle/Catalog/Effects",
        IdField = "effectId",
        NameField = "effectName",
        GroupName = "バトル",
        IconGlyph = "\uE945",
        Fields =
        [
            new() { JsonPropertyName = "effectId", DisplayName = "エフェクトID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 180 },
            new() { JsonPropertyName = "effectName", DisplayName = "エフェクト名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 160 },
            new() { JsonPropertyName = "totalDuration", DisplayName = "合計時間(秒)", Type = FieldType.Float, MinValue = 0, ListColumnWidth = 100 },
            new()
            {
                JsonPropertyName = "clips", DisplayName = "クリップ", Type = FieldType.Array, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "clipType", DisplayName = "クリップ種別", Type = FieldType.String },
                    new() { JsonPropertyName = "startTime", DisplayName = "開始時間", Type = FieldType.Float, MinValue = 0 },
                ]
            },
        ]
    };
}
