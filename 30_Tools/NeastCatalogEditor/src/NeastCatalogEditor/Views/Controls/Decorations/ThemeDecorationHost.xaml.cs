using System.Windows;
using System.Windows.Controls;

namespace NeastCatalogEditor.Views.Controls.Decorations;

/// <summary>
/// Reads the current theme's "NeastDecoStyle" resource and creates
/// the appropriate decoration overlays.
/// </summary>
public partial class ThemeDecorationHost : UserControl
{
    public ThemeDecorationHost()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Rebuild();
    }

    /// <summary>
    /// Call this when the theme changes to rebuild decoration overlays.
    /// </summary>
    public void Rebuild()
    {
        DecoContainer.Children.Clear();

        var decoStyle = TryFindResource("NeastDecoStyle") as string ?? "";

        switch (decoStyle)
        {
            case "nebula": // Astral Abyss
                DecoContainer.Children.Add(new NoiseOverlay());
                DecoContainer.Children.Add(new StarsOverlay());
                DecoContainer.Children.Add(new GlowOrb());
                break;

            case "royal": // Royal Crimson
                DecoContainer.Children.Add(new NoiseOverlay());
                DecoContainer.Children.Add(new ShimmerOverlay());
                break;

            case "gem": // Emerald Enigma
                DecoContainer.Children.Add(new GlowOrb());
                DecoContainer.Children.Add(new PearlLuster());
                break;

            case "grid": // Cybernetic Dawn
                DecoContainer.Children.Add(new GridPatternOverlay());
                break;

            case "steampunk": // Steampunk Grandeur
                DecoContainer.Children.Add(new NoiseOverlay());
                DecoContainer.Children.Add(new ShimmerOverlay());
                DecoContainer.Children.Add(new SteampunkRivets());
                break;

            case "bloom": // Galactic Bloom
                DecoContainer.Children.Add(new StarsOverlay());
                DecoContainer.Children.Add(new GlowOrb());
                DecoContainer.Children.Add(new PearlLuster());
                break;

            case "obsidian": // Obsidian Elegance
                DecoContainer.Children.Add(new NeonBorderGlow());
                break;

            case "mythic": // Mythic Glow
                DecoContainer.Children.Add(new NoiseOverlay());
                DecoContainer.Children.Add(new GlowOrb());
                DecoContainer.Children.Add(new ShimmerOverlay());
                DecoContainer.Children.Add(new GoldCorners());
                break;

            case "neon": // Quantum Flux
                DecoContainer.Children.Add(new NeonBorderGlow());
                break;

            case "silk": // Ethereal Silk
                DecoContainer.Children.Add(new PearlLuster());
                break;
        }
    }
}
