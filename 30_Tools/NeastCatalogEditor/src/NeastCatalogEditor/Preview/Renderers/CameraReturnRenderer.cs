using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// CameraReturnCtrl: Animate camera back to default position (0,0) and size.
/// Params: duration, easing
/// </summary>
public class CameraReturnRenderer : ControllerRenderer
{
    private double _duration;
    private string _easing = "ease_out_cubic";
    private double _startX, _startY, _startSize;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.3;
        _easing = data["easing"]?.GetValue<string>() ?? "ease_out_cubic";

        _startX = ctx.CameraX;
        _startY = ctx.CameraY;
        _startSize = ctx.CameraSize;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble(_easing, t);

        ctx.CameraX = _startX * (1 - eased);
        ctx.CameraY = _startY * (1 - eased);
        ctx.CameraSize = _startSize + (PreviewContext.BASE_CAMERA_SIZE - _startSize) * eased;
    }

    public override void Cleanup(PreviewContext ctx) { }
}
