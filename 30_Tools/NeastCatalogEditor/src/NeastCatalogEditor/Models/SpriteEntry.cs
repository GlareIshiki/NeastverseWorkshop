using System.Text.Json.Serialization;

namespace NeastCatalogEditor.Models;

public class SpriteEntry
{
    [JsonPropertyName("group")]
    public int Group { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("filePath")]
    public string FilePath { get; set; } = "";

    [JsonPropertyName("pivotX")]
    public double PivotX { get; set; } = 0.5;

    [JsonPropertyName("pivotY")]
    public double PivotY { get; set; } = 0.0;

    [JsonPropertyName("memo")]
    public string Memo { get; set; } = "";

    [JsonIgnore]
    public string DisplayLabel => string.IsNullOrEmpty(FilePath)
        ? $"{Group},{Index}"
        : $"{Group},{Index}  {Path.GetFileName(FilePath)}";
}
