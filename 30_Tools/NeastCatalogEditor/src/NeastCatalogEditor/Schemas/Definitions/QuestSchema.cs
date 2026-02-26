namespace NeastCatalogEditor.Schemas.Definitions;

public static class QuestSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "Quests",
        DisplayName = "クエスト",
        CatalogSubPath = "Features/Map/Catalog/Quests",
        IdField = "questId",
        NameField = "questTitle",
        GroupName = "マップ",
        IconGlyph = "\uE819",
        Fields =
        [
            new() { JsonPropertyName = "questId", DisplayName = "クエストID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 180 },
            new() { JsonPropertyName = "questTitle", DisplayName = "クエスト名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 180 },
            new() { JsonPropertyName = "questDescription", DisplayName = "説明", Type = FieldType.TextArea, ShowInList = false },
            new() { JsonPropertyName = "questType", DisplayName = "種別", Type = FieldType.Enum, EnumValues = ["Main", "Sub", "Event", "Tutorial"], ListColumnWidth = 80 },
            new() { JsonPropertyName = "areaId", DisplayName = "エリアID", Type = FieldType.IdReference, ReferenceCategory = "Areas", ListColumnWidth = 140 },
            new() { JsonPropertyName = "areaMapPositionX", DisplayName = "マップX", Type = FieldType.Float, MinValue = 0, MaxValue = 1, ShowInList = false },
            new() { JsonPropertyName = "areaMapPositionY", DisplayName = "マップY", Type = FieldType.Float, MinValue = 0, MaxValue = 1, ShowInList = false },
            new() { JsonPropertyName = "sortOrder", DisplayName = "表示順", Type = FieldType.Int, ListColumnWidth = 60 },
            new() { JsonPropertyName = "questIconId", DisplayName = "アイコンID", Type = FieldType.String, ShowInList = false },
            new()
            {
                JsonPropertyName = "steps", DisplayName = "ステップ", Type = FieldType.Array, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "type", DisplayName = "種別", Type = FieldType.Enum, EnumValues = ["Scenario", "Battle"] },
                    new() { JsonPropertyName = "targetId", DisplayName = "対象ID", Type = FieldType.String },
                ]
            },
            new() { JsonPropertyName = "rewardExp", DisplayName = "報酬EXP", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "rewardGold", DisplayName = "報酬ベル", Type = FieldType.Int, MinValue = 0, ListColumnWidth = 80 },
            new() { JsonPropertyName = "rewardItemIds", DisplayName = "報酬アイテム", Type = FieldType.StringArray, ShowInList = false },
            new() { JsonPropertyName = "prerequisiteQuestId", DisplayName = "前提クエスト", Type = FieldType.IdReference, ReferenceCategory = "Quests", ShowInList = false },
        ]
    };
}
