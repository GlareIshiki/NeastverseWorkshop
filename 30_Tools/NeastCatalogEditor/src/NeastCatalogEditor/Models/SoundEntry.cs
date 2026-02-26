using System.Text.Json.Serialization;

namespace NeastCatalogEditor.Models;

public class SoundEntry
{
    [JsonPropertyName("group")]
    public int Group { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("filePath")]
    public string FilePath { get; set; } = "";

    [JsonPropertyName("volume")]
    public double Volume { get; set; } = 1.0;

    [JsonPropertyName("memo")]
    public string Memo { get; set; } = "";

    [JsonIgnore]
    public string DisplayLabel => string.IsNullOrEmpty(FilePath)
        ? $"{Group},{Index}"
        : $"{Group},{Index}  {Path.GetFileName(FilePath)}";
}
