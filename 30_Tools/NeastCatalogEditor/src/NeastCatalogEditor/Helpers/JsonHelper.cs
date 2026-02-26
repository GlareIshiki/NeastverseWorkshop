using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Helpers;

public static class JsonHelper
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        IndentSize = 4,
    };

    private static readonly JsonDocumentOptions ReadOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static JsonNode? ParseFile(string filePath)
    {
        var text = File.ReadAllText(filePath, Encoding.UTF8);
        return JsonNode.Parse(text, documentOptions: ReadOptions);
    }

    public static void SaveFile(string filePath, JsonNode node)
    {
        var json = node.ToJsonString(WriteOptions);
        // BOM-less UTF-8
        File.WriteAllText(filePath, json, new UTF8Encoding(false));
    }

    public static string Format(JsonNode node)
    {
        return node.ToJsonString(WriteOptions);
    }

    public static bool DeepEquals(JsonNode? a, JsonNode? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return a.ToJsonString() == b.ToJsonString();
    }

    public static JsonNode? DeepClone(JsonNode? node)
    {
        if (node is null) return null;
        return JsonNode.Parse(node.ToJsonString());
    }
}
