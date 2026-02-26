using System.Text.Json.Nodes;
using NeastCatalogEditor.Schemas;

namespace NeastCatalogEditor.Services;

public class SearchService
{
    /// <summary>
    /// Filter items by search text. Searches across all string-type fields.
    /// </summary>
    public List<CatalogItem> Filter(
        List<CatalogItem> items,
        CatalogSchemaDefinition schema,
        string searchText,
        string? filterField = null,
        string? filterValue = null)
    {
        var result = items.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var lower = searchText.ToLowerInvariant();
            result = result.Where(item =>
            {
                foreach (var field in schema.Fields)
                {
                    if (field.Type is not (FieldType.String or FieldType.TextArea or FieldType.Enum))
                        continue;

                    var value = item.Data[field.JsonPropertyName]?.GetValue<string>();
                    if (value?.ToLowerInvariant().Contains(lower) == true)
                        return true;
                }
                // Also search filename
                return item.FileName.ToLowerInvariant().Contains(lower);
            });
        }

        if (filterField is not null && filterValue is not null)
        {
            result = result.Where(item =>
            {
                var value = item.Data[filterField]?.GetValue<string>();
                return value == filterValue;
            });
        }

        return result.ToList();
    }
}
