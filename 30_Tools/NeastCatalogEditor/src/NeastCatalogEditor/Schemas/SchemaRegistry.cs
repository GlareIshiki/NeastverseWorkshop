using NeastCatalogEditor.Schemas.Definitions;

namespace NeastCatalogEditor.Schemas;

public class SchemaRegistry
{
    private readonly Dictionary<string, CatalogSchemaDefinition> _schemas = new();

    public SchemaRegistry()
    {
        Register(ItemSchema.Create());
        Register(CharacterSchema.Create());
        Register(ScreenSettingsSchema.Create());
        Register(EnemySchema.Create());
        Register(EnemyGroupSchema.Create());
        Register(BattleCharacterStatusSchema.Create());
        Register(QuestSchema.Create());
        Register(AreaSchema.Create());
        Register(ChapterSchema.Create());
        Register(CommissionSchema.Create());
        Register(RecruitTagSchema.Create());
        Register(StorySchema.Create());
        Register(SpellSchema.Create());
        Register(ScenarioSchema.Create());
    }

    private void Register(CatalogSchemaDefinition schema)
    {
        _schemas[schema.CategoryName] = schema;
    }

    public CatalogSchemaDefinition? Get(string categoryName)
    {
        return _schemas.GetValueOrDefault(categoryName);
    }

    public IReadOnlyList<CatalogSchemaDefinition> GetAll()
    {
        return _schemas.Values.ToList();
    }

    public IReadOnlyList<CatalogSchemaDefinition> GetByGroup(string groupName)
    {
        return _schemas.Values.Where(s => s.GroupName == groupName).ToList();
    }

    public IReadOnlyList<string> GetGroups()
    {
        return _schemas.Values
            .Select(s => s.GroupName ?? "")
            .Distinct()
            .OrderBy(g => g)
            .ToList();
    }
}
