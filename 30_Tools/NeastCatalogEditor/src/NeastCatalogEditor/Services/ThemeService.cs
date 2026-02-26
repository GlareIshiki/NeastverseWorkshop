using System.Windows;

namespace NeastCatalogEditor.Services;

public class ThemeService
{
    private readonly AppSettingsService _settings;
    private readonly AppLogger _logger;

    public static readonly string[] AvailableThemes =
    [
        "AstralAbyss",
        "RoyalCrimson",
        "EmeraldEnigma",
        "CyberneticDawn",
        "SteampunkGrandeur",
        "GalacticBloom",
        "ObsidianElegance",
        "QuantumFlux",
        "MythicGlow",
        "EtherealSilk",
    ];

    public static readonly Dictionary<string, string> ThemeDisplayNames = new()
    {
        ["AstralAbyss"] = "Astral Abyss — アストラルアビス",
        ["RoyalCrimson"] = "Royal Crimson — ロイヤルクリムゾン",
        ["EmeraldEnigma"] = "Emerald Enigma — エメラルドエニグマ",
        ["CyberneticDawn"] = "Cybernetic Dawn — サイバネティックドーン",
        ["SteampunkGrandeur"] = "Steampunk Grandeur — スチームパンクグランデュール",
        ["GalacticBloom"] = "Galactic Bloom — ギャラクティックブルーム",
        ["ObsidianElegance"] = "Obsidian Elegance — オブシディアンエレガンス",
        ["QuantumFlux"] = "Quantum Flux — クアンタムフラックス",
        ["MythicGlow"] = "Mythic Glow — ミシックグロウ",
        ["EtherealSilk"] = "Ethereal Silk — エーテルシルク",
    };

    // Legacy theme name → new theme name migration
    private static readonly Dictionary<string, string> LegacyThemeMap = new()
    {
        ["CyberpunkNeon"] = "QuantumFlux",
        ["NeastverseOriginal"] = "AstralAbyss",
        ["MaterialDark"] = "RoyalCrimson",
        ["Dracula"] = "EmeraldEnigma",
        ["MonokaiPro"] = "CyberneticDawn",
        ["NordAurora"] = "SteampunkGrandeur",
        ["SolarizedDark"] = "GalacticBloom",
        ["GitHubDimmed"] = "ObsidianElegance",
        ["Glassmorphism"] = "MythicGlow",
        ["MidnightGold"] = "EtherealSilk",
    };

    public string CurrentTheme { get; private set; } = "AstralAbyss";

    /// <summary>Called after theme switch so MainWindow can rebuild decorations.</summary>
    public event Action? ThemeChanged;

    public ThemeService(AppSettingsService settings, AppLogger logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public void ApplyTheme(string themeName)
    {
        // Migrate legacy theme names
        if (LegacyThemeMap.TryGetValue(themeName, out var migrated))
        {
            _logger.Info("Theme", $"Migrating legacy theme '{themeName}' → '{migrated}'");
            themeName = migrated;
        }

        if (!AvailableThemes.Contains(themeName))
        {
            _logger.Warning("Theme", $"Unknown theme '{themeName}', falling back to AstralAbyss");
            themeName = "AstralAbyss";
        }

        try
        {
            var uri = new Uri($"pack://application:,,,/Themes/{themeName}Theme.xaml", UriKind.Absolute);
            var newDict = new ResourceDictionary { Source = uri };

            var app = Application.Current;
            var merged = app.Resources.MergedDictionaries;

            // Remove existing Neast theme (if any)
            ResourceDictionary? existing = null;
            foreach (var dict in merged)
            {
                if (dict.Source?.OriginalString.Contains("/Themes/") == true
                    && dict.Source.OriginalString.EndsWith("Theme.xaml"))
                {
                    existing = dict;
                    break;
                }
            }

            if (existing is not null)
                merged.Remove(existing);

            merged.Add(newDict);
            CurrentTheme = themeName;

            _settings.SelectedTheme = themeName;
            _settings.Save();

            _logger.Info("Theme", $"Applied theme: {themeName}");
            ThemeChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.Error("Theme", $"Failed to apply theme '{themeName}'", ex);
        }
    }

    public void ApplySavedTheme()
    {
        var saved = _settings.SelectedTheme;
        if (string.IsNullOrEmpty(saved))
            saved = "AstralAbyss";

        ApplyTheme(saved);
    }
}
