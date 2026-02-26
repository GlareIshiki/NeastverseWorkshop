namespace NeastCatalogEditor.Schemas.Definitions;

public static class EnemyGroupSchema
{
    public static CatalogSchemaDefinition Create() => new()
    {
        CategoryName = "EnemyGroups",
        DisplayName = "敵グループ",
        CatalogSubPath = "Features/Battle/Catalog/EnemyGroups",
        IdField = "groupId",
        NameField = "groupName",
        GroupName = "バトル",
        IconGlyph = "\uE902",
        IsArrayWrapper = true,
        ArrayWrapperProperty = "groups",
        Fields =
        [
            new() { JsonPropertyName = "groupId", DisplayName = "グループID", Type = FieldType.String, IsRequired = true, IsId = true, ListColumnWidth = 180 },
            new() { JsonPropertyName = "groupName", DisplayName = "グループ名", Type = FieldType.String, IsRequired = true, ListColumnWidth = 200 },
            new()
            {
                JsonPropertyName = "enemies", DisplayName = "敵一覧", Type = FieldType.Array, ShowInList = false,
                ArrayItemFields =
                [
                    new() { JsonPropertyName = "enemyId", DisplayName = "敵ID", Type = FieldType.String, ReferenceCategory = "Enemies" },
                    new() { JsonPropertyName = "level", DisplayName = "レベル", Type = FieldType.Int, MinValue = 1 },
                    new() { JsonPropertyName = "position", DisplayName = "位置", Type = FieldType.Int, MinValue = 0 },
                ]
            },
            new() { JsonPropertyName = "battleBgmId", DisplayName = "戦闘BGM", Type = FieldType.AudioFile, AudioSubDirectory = "BGM", ShowInList = false },
            new() { JsonPropertyName = "backgroundId", DisplayName = "背景ID", Type = FieldType.String, ShowInList = false },
        ]
    };
}
