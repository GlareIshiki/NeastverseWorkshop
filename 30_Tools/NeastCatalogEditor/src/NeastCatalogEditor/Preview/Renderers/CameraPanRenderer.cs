using System.Text.Json.Nodes;
using System.Windows;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// CameraPanCtrl: Multi-waypoint camera pan with optional zoom, easing.
/// Params: waypoints (JsonArray of "attacker"|"target"), duration, easing, zoomSize, restoreOnComplete
/// </summary>
public class CameraPanRenderer : ControllerRenderer
{
    private double _duration;
    private string _easing = "ease_in_out_cubic";
    private Point[] _waypoints = [];
    private double _startSize, _zoomSize;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.6;
        _easing = data["easing"]?.GetValue<string>() ?? "ease_in_out_cubic";
        _zoomSize = data["zoomSize"]?.GetValue<double>() ?? 0;
        _startSize = ctx.CameraSize;

        // Parse waypoints: first point is current camera position
        var wpArray = data["waypoints"] as JsonArray;
        var points = new List<Point> { new(ctx.CameraX, ctx.CameraY) };

        if (wpArray is not null)
        {
            foreach (var wp in wpArray)
            {
                var name = wp?.GetValue<string>() ?? "";
                var pos = name == "target" ? ctx.TargetWorldPos : ctx.AttackerWorldPos;
                points.Add(pos);
            }
        }

        _waypoints = points.ToArray();
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble(_easing, t);

        // Multi-waypoint interpolation
        if (_waypoints.Length >= 2)
        {
            int segments = _waypoints.Length - 1;
            double segT = eased * segments;
            int segIdx = Math.Min((int)segT, segments - 1);
            double localT = segT - segIdx;

            var from = _waypoints[segIdx];
            var to = _waypoints[segIdx + 1];
            ctx.CameraX = from.X + (to.X - from.X) * localT;
            ctx.CameraY = from.Y + (to.Y - from.Y) * localT;
        }

        // Optional zoom
        if (_zoomSize > 0)
            ctx.CameraSize = _startSize + (_zoomSize - _startSize) * eased;
    }

    public override void Cleanup(PreviewContext ctx) { }
}
