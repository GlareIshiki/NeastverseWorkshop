using System.Text.Json.Nodes;
using NeastCatalogEditor.Schemas;

namespace NeastCatalogEditor.Services;

public record ReferenceError(string SourceCategory, string SourceId, string FieldName, string TargetCategory, string TargetId);

public class CrossReferenceService
{
    private readonly CatalogFileService _fileService;
    private readonly SchemaRegistry _schemaRegistry;

    public CrossReferenceService(CatalogFileService fileService, SchemaRegistry schemaRegistry)
    {
        _fileService = fileService;
        _schemaRegistry = schemaRegistry;
    }

    /// <summary>
    /// Check all cross-category references and return broken ones.
    /// </summary>
    public List<ReferenceError> CheckAllReferences()
    {
        var errors = new List<ReferenceError>();

        // Build ID sets for each category
        var idSets = new Dictionary<string, HashSet<string>>();
        foreach (var schema in _schemaRegistry.GetAll())
        {
            var ids = new HashSet<string>();
            var items = _fileService.LoadAll(schema);
            foreach (var item in items)
            {
                var id = item.Data[schema.IdField]?.GetValue<string>();
                if (id is not null) ids.Add(id);
            }
            idSets[schema.CategoryName] = ids;
        }

        // Check references in each category
        foreach (var schema in _schemaRegistry.GetAll())
        {
            var items = _fileService.LoadAll(schema);
            foreach (var item in items)
            {
                var sourceId = item.Data[schema.IdField]?.GetValue<string>() ?? item.FileName;
                CheckFieldReferences(schema.CategoryName, sourceId, schema.Fields, item.Data, idSets, errors);
            }
        }

        return errors;
    }

    private void CheckFieldReferences(
        string sourceCategory,
        string sourceId,
        FieldDefinition[] fields,
        JsonObject data,
        Dictionary<string, HashSet<string>> idSets,
        List<ReferenceError> errors)
    {
        foreach (var field in fields)
        {
            var value = data[field.JsonPropertyName];

            // Direct reference field
            if (field.ReferenceCategory is not null && value is not null)
            {
                if (field.Type is FieldType.String or FieldType.IdReference)
                {
                    var refId = value.GetValue<string>();
                    if (!string.IsNullOrEmpty(refId) && idSets.TryGetValue(field.ReferenceCategory, out var ids))
                    {
                        if (!ids.Contains(refId))
                        {
                            errors.Add(new ReferenceError(
                                sourceCategory, sourceId, field.DisplayName,
                                field.ReferenceCategory, refId));
                        }
                    }
                }
            }

            // StringArray with references
            if (field.Type == FieldType.StringArray && field.ReferenceCategory is not null && value is JsonArray strArray)
            {
                foreach (var element in strArray)
                {
                    var refId = element?.GetValue<string>();
                    if (!string.IsNullOrEmpty(refId) && idSets.TryGetValue(field.ReferenceCategory, out var ids))
                    {
                        if (!ids.Contains(refId))
                        {
                            errors.Add(new ReferenceError(
                                sourceCategory, sourceId, field.DisplayName,
                                field.ReferenceCategory, refId));
                        }
                    }
                }
            }

            // Array items with references
            if (field.Type == FieldType.Array && field.ArrayItemFields is not null && value is JsonArray array)
            {
                foreach (var element in array)
                {
                    if (element is JsonObject obj)
                    {
                        foreach (var subField in field.ArrayItemFields)
                        {
                            if (subField.ReferenceCategory is not null)
                            {
                                var refId = obj[subField.JsonPropertyName]?.GetValue<string>();
                                if (!string.IsNullOrEmpty(refId) && idSets.TryGetValue(subField.ReferenceCategory, out var ids))
                                {
                                    if (!ids.Contains(refId))
                                    {
                                        errors.Add(new ReferenceError(
                                            sourceCategory, sourceId,
                                            $"{field.DisplayName}.{subField.DisplayName}",
                                            subField.ReferenceCategory, refId));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
