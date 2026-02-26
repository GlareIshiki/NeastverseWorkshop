using System.Text.Json.Nodes;
using System.Windows;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// DamageShakeCtrl: Target sprite random jitter with decay.
/// Fixed duration/intensity (matching Unity hardcoded values).
/// </summary>
public class DamageShakeRenderer : ControllerRenderer
{
    private Point _startPos;
    private readonly Random _rng = new();
    private const double SHAKE_INTENSITY = 0.15; // world units
    private const double SHAKE_DURATION = 0.2;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _startPos = ctx.TargetWorldPos;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed >= SHAKE_DURATION)
        {
            ctx.TargetWorldPos = _startPos;
            return;
        }

        double decay = 1.0 - (elapsed / SHAKE_DURATION);
        double ox = (_rng.NextDouble() * 2 - 1) * SHAKE_INTENSITY * decay;
        double oy = (_rng.NextDouble() * 2 - 1) * SHAKE_INTENSITY * decay;
        ctx.TargetWorldPos = new Point(_startPos.X + ox, _startPos.Y + oy);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        ctx.TargetWorldPos = _startPos;
    }
}
