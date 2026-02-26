using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using NeastCatalogEditor.Models;

namespace NeastCatalogEditor.Services;

/// <summary>
/// SAE (Sprite/Animation/Sound Editor) data read/write service.
/// Manages sprites.json, animations.json, sounds.json per character in Catalog/Characters/{charId}/.
/// </summary>
public class SaeFileService
{
    private readonly AppSettingsService _settings;
    private readonly AppLogger _logger;

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        IndentSize = 4,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault,
    };

    public SaeFileService(AppSettingsService settings, AppLogger logger)
    {
        _settings = settings;
        _logger = logger;
    }

    // ─── Path resolution ─────────────────────────────────────────

    /// <summary>
    /// Catalog/Characters/ directory.
    /// </summary>
    private string CharactersDir =>
        Path.Combine(_settings.CatalogBasePath, "Assets", "_Project", "Features", "Character", "Catalog");

    /// <summary>
    /// Catalog/Characters/{charId}/ directory.
    /// </summary>
    private string CharacterDir(string characterId) =>
        Path.Combine(CharactersDir, characterId);

    /// <summary>
    /// _Content/Images/Characters/ directory (for sprite image resolution).
    /// </summary>
    private string ImagesBaseDir =>
        Path.Combine(_settings.CatalogBasePath, "Assets", "_Content", "Images", "Characters");

    /// <summary>
    /// _Content/Audio/ directory (for sound file resolution).
    /// </summary>
    private string AudioBaseDir =>
        Path.Combine(_settings.CatalogBasePath, "Assets", "_Content", "Audio");

    /// <summary>
    /// Resolve a sprite relative path to absolute path.
    /// filePath is relative to _Content/Images/Characters/.
    /// </summary>
    public string ResolveImagePath(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return "";
        return Path.Combine(ImagesBaseDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>
    /// Resolve an audio relative path to absolute path.
    /// filePath is relative to _Content/Audio/.
    /// </summary>
    public string ResolveAudioPath(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return "";
        return Path.Combine(AudioBaseDir, relativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    /// <summary>
    /// Convert an absolute image path to relative path from _Content/Images/Characters/.
    /// </summary>
    public string ToRelativeImagePath(string absolutePath)
    {
        if (string.IsNullOrEmpty(absolutePath)) return "";
        var rel = Path.GetRelativePath(ImagesBaseDir, absolutePath);
        return rel.Replace('\\', '/');
    }

    /// <summary>
    /// Convert an absolute audio path to relative path from _Content/Audio/.
    /// </summary>
    public string ToRelativeAudioPath(string absolutePath)
    {
        if (string.IsNullOrEmpty(absolutePath)) return "";
        var rel = Path.GetRelativePath(AudioBaseDir, absolutePath);
        return rel.Replace('\\', '/');
    }

    // ─── Character enumeration ───────────────────────────────────

    /// <summary>
    /// Get all character IDs that have either a .json file or a subdirectory in Catalog/Characters/.
    /// </summary>
    public List<string> GetCharacterIds()
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(CharactersDir))
            return [];

        // From flat JSON files (e.g., hero.json → "hero")
        foreach (var file in Directory.GetFiles(CharactersDir, "*.json"))
        {
            ids.Add(Path.GetFileNameWithoutExtension(file));
        }

        // From subdirectories (e.g., hero/ → "hero")
        foreach (var dir in Directory.GetDirectories(CharactersDir))
        {
            ids.Add(Path.GetFileName(dir));
        }

        return ids.Order().ToList();
    }

    /// <summary>
    /// Check whether a character has SAE data (any of the 3 JSON files exist).
    /// </summary>
    public bool HasSaeData(string characterId)
    {
        var dir = CharacterDir(characterId);
        if (!Directory.Exists(dir)) return false;
        return File.Exists(Path.Combine(dir, "sprites.json"))
            || File.Exists(Path.Combine(dir, "animations.json"))
            || File.Exists(Path.Combine(dir, "sounds.json"));
    }

    // ─── Sprites ─────────────────────────────────────────────────

    public List<SpriteEntry> LoadSprites(string characterId)
    {
        var path = Path.Combine(CharacterDir(characterId), "sprites.json");
        return LoadList<SpriteEntry>(path, "sprites");
    }

    public void SaveSprites(string characterId, List<SpriteEntry> sprites)
    {
        var dir = CharacterDir(characterId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "sprites.json");
        SaveList(path, characterId, "sprites", sprites);
    }

    // ─── Animations ──────────────────────────────────────────────

    public List<AnimationAction> LoadAnimations(string characterId)
    {
        var path = Path.Combine(CharacterDir(characterId), "animations.json");
        return LoadList<AnimationAction>(path, "animations");
    }

    public void SaveAnimations(string characterId, List<AnimationAction> animations)
    {
        var dir = CharacterDir(characterId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "animations.json");
        SaveList(path, characterId, "animations", animations);
    }

    // ─── Sounds ──────────────────────────────────────────────────

    public List<SoundEntry> LoadSounds(string characterId)
    {
        var path = Path.Combine(CharacterDir(characterId), "sounds.json");
        return LoadList<SoundEntry>(path, "sounds");
    }

    public void SaveSounds(string characterId, List<SoundEntry> sounds)
    {
        var dir = CharacterDir(characterId);
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "sounds.json");
        SaveList(path, characterId, "sounds", sounds);
    }

    // ─── Generic JSON helpers ────────────────────────────────────

    private List<T> LoadList<T>(string path, string arrayProperty)
    {
        if (!File.Exists(path))
            return [];

        try
        {
            var text = File.ReadAllText(path, Encoding.UTF8);
            var doc = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });

            if (doc is JsonObject obj && obj[arrayProperty] is JsonArray array)
            {
                return array.Deserialize<List<T>>(ReadOptions) ?? [];
            }
        }
        catch (Exception ex)
        {
            _logger.Error("SaeFile", $"Error loading {path}: {ex.Message}");
        }

        return [];
    }

    private void SaveList<T>(string path, string characterId, string arrayProperty, List<T> items)
    {
        var root = new JsonObject
        {
            ["characterId"] = characterId,
            [arrayProperty] = JsonSerializer.SerializeToNode(items, WriteOptions),
        };

        var json = root.ToJsonString(WriteOptions);
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }
}
