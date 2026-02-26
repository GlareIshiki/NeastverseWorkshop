using System.Text.Json.Nodes;
using System.Windows;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// UnitTremorCtrl: Attacker sprite jitter with increasing magnitude.
/// Params: duration, startMag, endMag (world units)
/// </summary>
public class UnitTremorRenderer : ControllerRenderer
{
    private double _duration, _startMag, _endMag;
    private Point _basePos;
    private readonly Random _rng = new();

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.5;
        _startMag = data["startMag"]?.GetValue<double>() ?? 0.02;
        _endMag = data["endMag"]?.GetValue<double>() ?? 0.08;
        _basePos = ctx.AttackerWorldPos;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double mag = _startMag + (_endMag - _startMag) * t;
        double ox = (_rng.NextDouble() * 2 - 1) * mag;
        double oy = (_rng.NextDouble() * 2 - 1) * mag;
        ctx.AttackerWorldPos = new Point(_basePos.X + ox, _basePos.Y + oy);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        ctx.AttackerWorldPos = _basePos;
    }
}
