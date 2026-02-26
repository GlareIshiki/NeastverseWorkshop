using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Services;

public class AppSettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NeastCatalogEditor", "settings.json");

    private readonly AppLogger _logger;
    private JsonObject _settings = new();

    public AppSettingsService(AppLogger logger)
    {
        _logger = logger;
    }

    public string CatalogBasePath
    {
        get => GetString("catalogBasePath", "");
        set => Set("catalogBasePath", value);
    }

    public string LastOpenedCategory
    {
        get => GetString("lastOpenedCategory", "");
        set => Set("lastOpenedCategory", value);
    }

    public double WindowWidth
    {
        get => GetDouble("windowWidth", 1400);
        set => Set("windowWidth", value);
    }

    public double WindowHeight
    {
        get => GetDouble("windowHeight", 900);
        set => Set("windowHeight", value);
    }

    public string SelectedTheme
    {
        get => GetString("selectedTheme", "CyberpunkNeon");
        set => Set("selectedTheme", value);
    }

    public void Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                _settings = JsonNode.Parse(json)?.AsObject() ?? new JsonObject();
                _logger.Info("Settings", $"Loaded from {SettingsPath}");
            }
            else
            {
                _logger.Info("Settings", $"settings.json not found at {SettingsPath}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Settings", "Failed to load settings", ex);
            _settings = new JsonObject();
        }

        // CatalogBasePathが未設定なら自動検出を試みる
        if (string.IsNullOrEmpty(CatalogBasePath))
        {
            _logger.Info("Settings", "CatalogBasePath is empty, trying auto-detect...");
            TryAutoDetectCatalogPath();
        }
    }

    private void TryAutoDetectCatalogPath()
    {
        var candidates = new[]
        {
            @"K:\Work\UnityProject\NeastverseProject\Neastverse",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "NeastverseProject", "Neastverse"),
        };

        foreach (var path in candidates)
        {
            if (Directory.Exists(Path.Combine(path, "Assets", "_Project", "Catalog")))
            {
                CatalogBasePath = path;
                Save();
                _logger.Info("Settings", $"Auto-detected CatalogBasePath: {path}");
                return;
            }
        }

        _logger.Warning("Settings", "Auto-detect failed: no valid catalog path found");
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(SettingsPath, _settings.ToJsonString(options));
            _logger.Debug("Settings", $"Saved to {SettingsPath}");
        }
        catch (Exception ex)
        {
            _logger.Error("Settings", "Failed to save settings", ex);
        }
    }

    private string GetString(string key, string defaultValue)
    {
        return _settings[key]?.GetValue<string>() ?? defaultValue;
    }

    private double GetDouble(string key, double defaultValue)
    {
        return _settings[key]?.GetValue<double>() ?? defaultValue;
    }

    private void Set(string key, string value)
    {
        _settings[key] = value;
    }

    private void Set(string key, double value)
    {
        _settings[key] = value;
    }
}
