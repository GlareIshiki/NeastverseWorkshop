using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ScreenShakeCtrl: Camera jitter with decay.
/// Params: intensity (in pixels at 100 PPU), duration
/// </summary>
public class ScreenShakeRenderer : ControllerRenderer
{
    private double _intensity;
    private double _duration;
    private double _baseCameraX, _baseCameraY;
    private readonly Random _rng = new();

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _intensity = data["intensity"]?.GetValue<double>() ?? 5.0;
        _duration = data["duration"]?.GetValue<double>() ?? 0.3;
        _baseCameraX = ctx.CameraX;
        _baseCameraY = ctx.CameraY;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed >= _duration)
        {
            // Restore to base position
            ctx.CameraX = _baseCameraX;
            ctx.CameraY = _baseCameraY;
            return;
        }

        // Decaying intensity
        double decay = 1.0 - (elapsed / _duration);
        // Convert pixel intensity to world units (PPU = 1080 / (2 * cameraSize))
        double ppu = PreviewContext.SCREEN_HEIGHT / (2.0 * ctx.CameraSize);
        double worldIntensity = _intensity / ppu * decay;

        double offsetX = (_rng.NextDouble() * 2 - 1) * worldIntensity;
        double offsetY = (_rng.NextDouble() * 2 - 1) * worldIntensity;

        ctx.CameraX = _baseCameraX + offsetX;
        ctx.CameraY = _baseCameraY + offsetY;
    }

    public override void Cleanup(PreviewContext ctx)
    {
        ctx.CameraX = _baseCameraX;
        ctx.CameraY = _baseCameraY;
    }
}
