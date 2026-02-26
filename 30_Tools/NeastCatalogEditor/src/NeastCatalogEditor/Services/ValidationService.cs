using System.Text.Json.Nodes;
using NeastCatalogEditor.Schemas;

namespace NeastCatalogEditor.Services;

public record ValidationError(string Category, string ItemId, string FieldName, string Message, ValidationSeverity Severity);

public enum ValidationSeverity
{
    Error,
    Warning,
}

public class ValidationService
{
    private readonly CatalogFileService _fileService;
    private readonly SchemaRegistry _schemaRegistry;

    public ValidationService(CatalogFileService fileService, SchemaRegistry schemaRegistry)
    {
        _fileService = fileService;
        _schemaRegistry = schemaRegistry;
    }

    /// <summary>
    /// Validate a single item against its schema.
    /// </summary>
    public List<ValidationError> ValidateItem(CatalogSchemaDefinition schema, JsonObject data, string itemId)
    {
        var errors = new List<ValidationError>();

        foreach (var field in schema.Fields)
        {
            var value = data[field.JsonPropertyName];

            // Required field check
            if (field.IsRequired && IsEmpty(value, field.Type))
            {
                errors.Add(new ValidationError(
                    schema.CategoryName, itemId, field.DisplayName,
                    $"{field.DisplayName}は必須です", ValidationSeverity.Error));
            }

            if (value is null) continue;

            // Type mismatch check (also prevents crashes in subsequent type-specific validation)
            if (!IsExpectedType(field.Type, value))
            {
                errors.Add(new ValidationError(
                    schema.CategoryName, itemId, field.DisplayName,
                    $"フィールド '{field.JsonPropertyName}' の型が不正です (期待: {field.Type}, 実際: {DescribeJsonType(value)})",
                    ValidationSeverity.Warning));
                continue;
            }

            // Enum validation
            if (field.Type == FieldType.Enum && field.EnumValues is not null)
            {
                var strVal = value.GetValue<string>();
                if (!string.IsNullOrEmpty(strVal) && !field.EnumValues.Contains(strVal))
                {
                    errors.Add(new ValidationError(
                        schema.CategoryName, itemId, field.DisplayName,
                        $"'{strVal}' は有効な値ではありません ({string.Join(", ", field.EnumValues)})",
                        ValidationSeverity.Error));
                }
            }

            // Numeric range validation
            if (field.Type == FieldType.Int)
            {
                var intVal = value.GetValue<int>();
                if (field.MinValue.HasValue && intVal < field.MinValue.Value)
                {
                    errors.Add(new ValidationError(
                        schema.CategoryName, itemId, field.DisplayName,
                        $"値 {intVal} が最小値 {field.MinValue.Value} を下回っています",
                        ValidationSeverity.Error));
                }
                if (field.MaxValue.HasValue && intVal > field.MaxValue.Value)
                {
                    errors.Add(new ValidationError(
                        schema.CategoryName, itemId, field.DisplayName,
                        $"値 {intVal} が最大値 {field.MaxValue.Value} を超えています",
                        ValidationSeverity.Error));
                }
            }

            if (field.Type == FieldType.Float)
            {
                var dblVal = value.GetValue<double>();
                if (field.MinValue.HasValue && dblVal < field.MinValue.Value)
                {
                    errors.Add(new ValidationError(
                        schema.CategoryName, itemId, field.DisplayName,
                        $"値 {dblVal:F2} が最小値 {field.MinValue.Value} を下回っています",
                        ValidationSeverity.Error));
                }
                if (field.MaxValue.HasValue && dblVal > field.MaxValue.Value)
                {
                    errors.Add(new ValidationError(
                        schema.CategoryName, itemId, field.DisplayName,
                        $"値 {dblVal:F2} が最大値 {field.MaxValue.Value} を超えています",
                        ValidationSeverity.Error));
                }
            }
        }

        // Unknown fields check: JSON keys not in schema
        CheckUnknownFields(schema, data, itemId, errors);

        // Missing fields check: schema fields not in JSON (non-required only)
        CheckMissingFields(schema, data, itemId, errors);

        return errors;
    }

    /// <summary>
    /// Validate all items in a category, including ID duplicate checks.
    /// </summary>
    public List<ValidationError> ValidateCategory(CatalogSchemaDefinition schema)
    {
        var errors = new List<ValidationError>();
        var items = _fileService.LoadAll(schema);

        // ID duplicate check
        var idCounts = new Dictionary<string, int>();
        foreach (var item in items)
        {
            var id = item.Data[schema.IdField]?.GetValue<string>() ?? "";
            idCounts[id] = idCounts.GetValueOrDefault(id) + 1;
        }

        var duplicateIds = idCounts.Where(kv => kv.Value > 1).Select(kv => kv.Key).ToHashSet();

        foreach (var item in items)
        {
            var id = item.Data[schema.IdField]?.GetValue<string>() ?? item.FileName;

            // Per-item validation
            errors.AddRange(ValidateItem(schema, item.Data, id));

            // Duplicate ID check
            if (duplicateIds.Contains(id))
            {
                errors.Add(new ValidationError(
                    schema.CategoryName, id, schema.IdField,
                    $"ID '{id}' が重複しています", ValidationSeverity.Error));
            }
        }

        return errors;
    }

    /// <summary>
    /// Validate all categories.
    /// </summary>
    public List<ValidationError> ValidateAll()
    {
        var errors = new List<ValidationError>();
        foreach (var schema in _schemaRegistry.GetAll())
        {
            if (schema.IsReadOnly) continue;
            errors.AddRange(ValidateCategory(schema));
        }
        return errors;
    }

    private static bool IsEmpty(JsonNode? value, FieldType type)
    {
        if (value is null) return true;
        return type switch
        {
            FieldType.String or FieldType.TextArea or FieldType.Enum or FieldType.FilePath or FieldType.IdReference
                => string.IsNullOrWhiteSpace(value.GetValue<string>()),
            _ => false,
        };
    }

    private static void CheckUnknownFields(
        CatalogSchemaDefinition schema, JsonObject data, string itemId,
        List<ValidationError> errors)
    {
        var knownKeys = new HashSet<string>(schema.Fields.Select(f => f.JsonPropertyName));
        foreach (var key in data.Select(kv => kv.Key))
        {
            if (!knownKeys.Contains(key))
            {
                errors.Add(new ValidationError(
                    schema.CategoryName, itemId, key,
                    $"未定義のフィールド '{key}' がJSONに存在します",
                    ValidationSeverity.Warning));
            }
        }
    }

    private static void CheckMissingFields(
        CatalogSchemaDefinition schema, JsonObject data, string itemId,
        List<ValidationError> errors)
    {
        foreach (var field in schema.Fields)
        {
            if (field.IsRequired || field.IsReadOnly) continue;
            if (!data.ContainsKey(field.JsonPropertyName))
            {
                errors.Add(new ValidationError(
                    schema.CategoryName, itemId, field.DisplayName,
                    $"フィールド '{field.JsonPropertyName}' がJSONに存在しません",
                    ValidationSeverity.Warning));
            }
        }
    }

    private static bool IsExpectedType(FieldType expectedType, JsonNode value)
    {
        return expectedType switch
        {
            FieldType.String or FieldType.TextArea or FieldType.Enum
                or FieldType.FilePath or FieldType.IdReference or FieldType.Color
                => value is JsonValue jv && jv.TryGetValue<string>(out _),
            FieldType.Int
                => value is JsonValue jvInt && jvInt.TryGetValue<int>(out _),
            FieldType.Float
                => value is JsonValue jvDbl && jvDbl.TryGetValue<double>(out _),
            FieldType.Bool
                => value is JsonValue jvBool && jvBool.TryGetValue<bool>(out _),
            FieldType.Array or FieldType.StringArray
                => value is JsonArray,
            FieldType.Object or FieldType.KeyValue
                => value is JsonObject,
            _ => true,
        };
    }

    private static string DescribeJsonType(JsonNode value)
    {
        if (value is JsonArray) return "Array";
        if (value is JsonObject) return "Object";
        if (value is JsonValue jv)
        {
            if (jv.TryGetValue<bool>(out _)) return "Bool";
            if (jv.TryGetValue<long>(out _)) return "Number";
            if (jv.TryGetValue<double>(out _)) return "Number";
            if (jv.TryGetValue<string>(out _)) return "String";
        }
        return "Unknown";
    }
}
