using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// CameraFocusCtrl: Pan camera to a focus target + zoom, with easing.
/// Params: focusTarget ("attacker"|"target"), zoomSize, duration, easing
/// </summary>
public class CameraFocusRenderer : ControllerRenderer
{
    private double _duration;
    private string _easing = "ease_in_out_cubic";
    private double _targetX, _targetY, _targetSize;
    private double _startX, _startY, _startSize;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.4;
        _easing = data["easing"]?.GetValue<string>() ?? "ease_in_out_cubic";
        var zoomSize = data["zoomSize"]?.GetValue<double>() ?? 5.0;
        var focusTarget = data["focusTarget"]?.GetValue<string>() ?? "attacker";

        _startX = ctx.CameraX;
        _startY = ctx.CameraY;
        _startSize = ctx.CameraSize;

        var targetPos = focusTarget == "target" ? ctx.TargetWorldPos : ctx.AttackerWorldPos;
        _targetX = targetPos.X;
        _targetY = targetPos.Y;
        _targetSize = zoomSize > 0 ? zoomSize : _startSize;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble(_easing, t);

        ctx.CameraX = _startX + (_targetX - _startX) * eased;
        ctx.CameraY = _startY + (_targetY - _startY) * eased;
        ctx.CameraSize = _startSize + (_targetSize - _startSize) * eased;
    }

    public override void Cleanup(PreviewContext ctx) { }
}
