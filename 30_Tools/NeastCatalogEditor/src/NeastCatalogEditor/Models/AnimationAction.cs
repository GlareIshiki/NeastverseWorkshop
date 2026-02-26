using System.Text.Json.Serialization;

namespace NeastCatalogEditor.Models;

public class AnimationFrame
{
    [JsonPropertyName("group")]
    public int Group { get; set; }

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("offsetX")]
    public int OffsetX { get; set; }

    [JsonPropertyName("offsetY")]
    public int OffsetY { get; set; }

    [JsonPropertyName("ticks")]
    public int Ticks { get; set; } = 8;

    [JsonPropertyName("soundGroup")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int SoundGroup { get; set; } = -1;

    [JsonPropertyName("soundIndex")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int SoundIndex { get; set; } = -1;

    [JsonIgnore]
    public string SpriteLabel => $"{Group},{Index}";

    [JsonIgnore]
    public string SoundLabel => SoundGroup >= 0 && SoundIndex >= 0
        ? $"{SoundGroup},{SoundIndex}"
        : "-";
}

public class AnimationAction
{
    [JsonPropertyName("actionId")]
    public int ActionId { get; set; }

    [JsonPropertyName("actionName")]
    public string ActionName { get; set; } = "";

    [JsonPropertyName("loop")]
    public bool Loop { get; set; }

    [JsonPropertyName("frames")]
    public List<AnimationFrame> Frames { get; set; } = new();

    [JsonIgnore]
    public string DisplayLabel => $"Action {ActionId}: {ActionName}";
}
