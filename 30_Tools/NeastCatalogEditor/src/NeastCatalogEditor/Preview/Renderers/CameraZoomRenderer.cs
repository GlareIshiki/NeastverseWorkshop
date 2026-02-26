using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// CameraZoomCtrl: 3-phase zoom (in → hold → out).
/// Params: targetSize, zoomInTime, holdTime, zoomOutTime
/// Matches CameraWorkCalculator.CalculateTargetFocusZoom from Unity.
/// </summary>
public class CameraZoomRenderer : ControllerRenderer
{
    private double _targetSize;
    private double _zoomInTime, _holdTime, _zoomOutTime;
    private double _startSize;
    private double _focusX, _focusY;
    private double _startX, _startY;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _targetSize = data["targetSize"]?.GetValue<double>() ?? 3.5;
        _zoomInTime = data["zoomInTime"]?.GetValue<double>() ?? 0.3;
        _holdTime = data["holdTime"]?.GetValue<double>() ?? 0.5;
        _zoomOutTime = data["zoomOutTime"]?.GetValue<double>() ?? 0.3;

        _startX = ctx.CameraX;
        _startY = ctx.CameraY;
        _startSize = ctx.CameraSize;

        // Focus on midpoint between attacker and target
        _focusX = (ctx.AttackerWorldPos.X + ctx.TargetWorldPos.X) / 2;
        _focusY = (ctx.AttackerWorldPos.Y + ctx.TargetWorldPos.Y) / 2;

        // Clamp minimum zoom size
        _targetSize = Math.Max(_targetSize, 1.0);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed < _zoomInTime)
        {
            // Phase 0: Zoom in
            double t = _zoomInTime > 0 ? elapsed / _zoomInTime : 1;
            double eased = EasingHelper.EvaluateDouble("ease_in_out_cubic", t);
            ctx.CameraX = _startX + (_focusX - _startX) * eased;
            ctx.CameraY = _startY + (_focusY - _startY) * eased;
            ctx.CameraSize = _startSize + (_targetSize - _startSize) * eased;
        }
        else if (elapsed < _zoomInTime + _holdTime)
        {
            // Phase 1: Hold
            ctx.CameraX = _focusX;
            ctx.CameraY = _focusY;
            ctx.CameraSize = _targetSize;
        }
        else
        {
            // Phase 2: Zoom out / return
            double phaseElapsed = elapsed - _zoomInTime - _holdTime;
            double t = _zoomOutTime > 0 ? Math.Clamp(phaseElapsed / _zoomOutTime, 0, 1) : 1;
            double eased = EasingHelper.EvaluateDouble("ease_in_out_cubic", t);
            ctx.CameraX = _focusX + (_startX - _focusX) * eased;
            ctx.CameraY = _focusY + (_startY - _focusY) * eased;
            ctx.CameraSize = _targetSize + (_startSize - _targetSize) * eased;
        }
    }

    public override void Cleanup(PreviewContext ctx) { }
}
