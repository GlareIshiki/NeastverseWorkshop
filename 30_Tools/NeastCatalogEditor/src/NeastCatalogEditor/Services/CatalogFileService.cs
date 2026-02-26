using System.Text.Json.Nodes;
using NeastCatalogEditor.Helpers;
using NeastCatalogEditor.Schemas;

namespace NeastCatalogEditor.Services;

public record CatalogItem(string FilePath, string FileName, JsonObject Data);

public class CatalogFileService
{
    private readonly AppSettingsService _settings;
    private readonly AppLogger _logger;

    public CatalogFileService(AppSettingsService settings, AppLogger logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public string GetCatalogDirectory(CatalogSchemaDefinition schema)
    {
        return PathHelper.GetCatalogPath(_settings.CatalogBasePath, schema.CatalogSubPath);
    }

    /// <summary>
    /// Load all items for a given schema definition.
    /// For array-wrapper schemas, extracts items from the wrapper array.
    /// </summary>
    public List<CatalogItem> LoadAll(CatalogSchemaDefinition schema)
    {
        // ScreenSettings: scattered across Features/*/Catalog/ScreenSettings/
        if (schema.CategoryName == "ScreenSettings")
            return LoadScreenSettings();

        var dir = GetCatalogDirectory(schema);
        if (!Directory.Exists(dir))
            return [];

        var items = new List<CatalogItem>();
        var searchOption = schema.CategoryName == "Scenarios" ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(dir, "*.json", searchOption);

        foreach (var file in files.OrderBy(f => f))
        {
            try
            {
                var node = JsonHelper.ParseFile(file);
                if (node is null) continue;

                if (schema.IsArrayWrapper && schema.ArrayWrapperProperty is not null)
                {
                    if (node is JsonObject wrapper &&
                        wrapper[schema.ArrayWrapperProperty] is JsonArray array)
                    {
                        foreach (var element in array)
                        {
                            if (element is JsonObject obj)
                            {
                                items.Add(new CatalogItem(file, Path.GetFileName(file), obj));
                            }
                        }
                    }
                }
                else if (node is JsonObject obj)
                {
                    items.Add(new CatalogItem(file, Path.GetFileName(file), obj));
                }
            }
            catch (Exception ex)
            {
                _logger.Error("CatalogFile", $"Error loading {file}: {ex.Message}");
            }
        }

        return items;
    }

    /// <summary>
    /// Save a single item. For non-array-wrapper schemas.
    /// </summary>
    public void SaveItem(string filePath, JsonObject data)
    {
        JsonHelper.SaveFile(filePath, data);
    }

    /// <summary>
    /// Save items back to an array-wrapper file.
    /// </summary>
    public void SaveArrayWrapper(string filePath, string wrapperProperty, List<JsonObject> items)
    {
        var existing = JsonHelper.ParseFile(filePath);
        if (existing is JsonObject wrapper)
        {
            var array = new JsonArray();
            foreach (var item in items)
            {
                array.Add(JsonHelper.DeepClone(item));
            }
            wrapper[wrapperProperty] = array;
            JsonHelper.SaveFile(filePath, wrapper);
        }
    }

    /// <summary>
    /// Create a new JSON file with default values from schema.
    /// </summary>
    public string CreateNewItem(CatalogSchemaDefinition schema, string id)
    {
        var obj = new JsonObject();
        foreach (var field in schema.Fields)
        {
            if (field.DefaultValue is not null)
            {
                obj[field.JsonPropertyName] = JsonValue.Create(field.DefaultValue);
            }
            else
            {
                obj[field.JsonPropertyName] = GetDefaultForType(field.Type);
            }

            if (field.IsId)
            {
                obj[field.JsonPropertyName] = id;
            }
        }

        var dir = GetCatalogDirectory(schema);
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{id}.json");
        JsonHelper.SaveFile(filePath, obj);
        return filePath;
    }

    /// <summary>
    /// Delete a JSON file.
    /// </summary>
    public void DeleteItem(string filePath)
    {
        if (File.Exists(filePath))
            File.Delete(filePath);
    }

    /// <summary>
    /// Get statistics for dashboard.
    /// </summary>
    public (int fileCount, long totalSize) GetDirectoryStats(CatalogSchemaDefinition schema)
    {
        if (schema.CategoryName == "ScreenSettings")
        {
            var ssItems = LoadScreenSettings();
            var ssSize = ssItems.Sum(i => new FileInfo(i.FilePath).Length);
            return (ssItems.Count, ssSize);
        }

        var dir = GetCatalogDirectory(schema);
        if (!Directory.Exists(dir))
            return (0, 0);

        var searchOption = schema.CategoryName == "Scenarios" ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.GetFiles(dir, "*.json", searchOption);
        var totalSize = files.Sum(f => new FileInfo(f).Length);
        return (files.Length, totalSize);
    }

    /// <summary>
    /// ScreenSettings JSONs are scattered across Features/*/Catalog/ScreenSettings/.
    /// Scan all matching directories under Features/.
    /// </summary>
    private List<CatalogItem> LoadScreenSettings()
    {
        var featuresDir = Path.Combine(_settings.CatalogBasePath, "Assets", "_Project", "Features");
        if (!Directory.Exists(featuresDir))
            return [];

        var items = new List<CatalogItem>();
        var files = Directory.GetFiles(featuresDir, "*.json", SearchOption.AllDirectories)
            .Where(f => f.Replace('\\', '/').Contains("/ScreenSettings/"))
            .OrderBy(f => f);

        foreach (var file in files)
        {
            try
            {
                var node = JsonHelper.ParseFile(file);
                if (node is JsonObject obj)
                    items.Add(new CatalogItem(file, Path.GetFileName(file), obj));
            }
            catch (Exception ex)
            {
                _logger.Error("CatalogFile", $"Error loading {file}: {ex.Message}");
            }
        }

        return items;
    }

    private static JsonNode? GetDefaultForType(FieldType type) => type switch
    {
        FieldType.String => "",
        FieldType.TextArea => "",
        FieldType.Int => 0,
        FieldType.Float => 0.0,
        FieldType.Bool => false,
        FieldType.Enum => "",
        FieldType.Array or FieldType.StringArray => new JsonArray(),
        FieldType.Object => new JsonObject(),
        FieldType.Color => "#FFFFFFFF",
        _ => null,
    };
}
