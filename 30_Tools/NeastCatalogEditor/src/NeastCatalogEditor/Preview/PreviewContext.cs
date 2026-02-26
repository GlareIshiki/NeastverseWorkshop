using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview;

/// <summary>
/// Shared state for the spell preview canvas.
/// All coordinates are in virtual screen space (1920x1080).
/// A Viewbox scales the canvas to fit the actual UI area.
/// </summary>
public class PreviewContext
{
    // Canvas layers (stacked in render order)
    public Canvas BgLayer { get; set; } = null!;
    public Canvas UnitLayer { get; set; } = null!;
    public Canvas EffectLayer { get; set; } = null!;
    public Canvas OverlayLayer { get; set; } = null!;
    public Canvas UiLayer { get; set; } = null!;

    // World canvas root (receives camera RenderTransform)
    public FrameworkElement? WorldCanvas { get; set; }

    // Camera state (world coordinates, orthographic — set by camera renderers)
    public double CameraX { get; set; }
    public double CameraY { get; set; }
    public double CameraSize { get; set; } = BASE_CAMERA_SIZE;
    public const double BASE_CAMERA_SIZE = 5.4;

    // Camera simulation toggle
    public bool CameraSimulationEnabled { get; set; } = true;

    // Unit positions (world coordinates)
    public Point AttackerWorldPos { get; set; } = new(-3.5, 0);
    public Point TargetWorldPos { get; set; } = new(3.5, 0);

    // Unit visual elements
    public FrameworkElement? AttackerElement { get; set; }
    public FrameworkElement? TargetElement { get; set; }

    // Screen constants (matching Unity battle UI: 1920x1080)
    public const double SCREEN_WIDTH = 1920.0;
    public const double SCREEN_HEIGHT = 1080.0;
    public const double SCREEN_CENTER_X = 960.0;
    public const double SCREEN_CENTER_Y = 540.0;

    /// <summary>PPU at base camera (for renderer sizing calculations).</summary>
    public const double BASE_PPU = SCREEN_HEIGHT / (2.0 * BASE_CAMERA_SIZE);

    /// <summary>
    /// Convert world coordinate to screen pixel position (1920x1080 space).
    /// Always uses base camera — the canvas RenderTransform handles actual camera.
    /// </summary>
    public Point WorldToScreen(double worldX, double worldY)
    {
        double screenX = worldX * BASE_PPU + SCREEN_CENTER_X;
        double screenY = SCREEN_CENTER_Y - worldY * BASE_PPU;
        return new Point(screenX, screenY);
    }

    /// <summary>Reset camera to default state.</summary>
    public void ResetCamera()
    {
        CameraX = 0;
        CameraY = 0;
        CameraSize = BASE_CAMERA_SIZE;
        ApplyCameraTransform();
    }

    /// <summary>Update unit element positions and apply camera transform.</summary>
    public void UpdateUnitPositions()
    {
        PositionElement(AttackerElement, AttackerWorldPos);
        PositionElement(TargetElement, TargetWorldPos);
        ApplyCameraTransform();
    }

    /// <summary>Apply camera zoom/pan as a RenderTransform on the world canvas.</summary>
    public void ApplyCameraTransform()
    {
        if (WorldCanvas is null) return;

        if (!CameraSimulationEnabled)
        {
            WorldCanvas.RenderTransform = Transform.Identity;
            return;
        }

        // Scale: BASE / CameraSize (smaller CameraSize = zoom in = bigger scale)
        double scale = BASE_CAMERA_SIZE / CameraSize;

        // Translate: camera offset in screen pixels
        double ppu = SCREEN_HEIGHT / (2.0 * CameraSize);
        double translateX = -CameraX * ppu;
        double translateY = CameraY * ppu;

        var tg = new TransformGroup();
        tg.Children.Add(new ScaleTransform(scale, scale, SCREEN_CENTER_X, SCREEN_CENTER_Y));
        tg.Children.Add(new TranslateTransform(translateX, translateY));
        WorldCanvas.RenderTransform = tg;
    }

    private void PositionElement(FrameworkElement? element, Point worldPos)
    {
        if (element is null) return;
        var screen = WorldToScreen(worldPos.X, worldPos.Y);
        Canvas.SetLeft(element, screen.X - element.Width / 2);
        Canvas.SetTop(element, screen.Y - element.Height);
    }
}
