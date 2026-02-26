using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ProjectileCtrl: Projectile moving from attacker to target along a path.
/// Params: path ("Parabolic"|"Linear"|"Accelerated"), duration, startScale, endScale, startColor, endColor
/// </summary>
public class ProjectileRenderer : ControllerRenderer
{
    private Ellipse? _projectile;
    private double _duration;
    private string _path = "Parabolic";
    private double _startScale, _endScale;
    private Color _startColor, _endColor;
    private Point _from, _to;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.5;
        _path = data["path"]?.GetValue<string>() ?? "Parabolic";
        _startScale = data["startScale"]?.GetValue<double>() ?? 0.5;
        _endScale = data["endScale"]?.GetValue<double>() ?? 1.0;
        _startColor = ReadColor(data["startColor"] as JsonObject, 255, 255, 255);
        _endColor = ReadColor(data["endColor"] as JsonObject, 255, 204, 50);

        _from = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _to = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        _projectile = new Ellipse
        {
            Width = 20, Height = 20,
            Fill = new SolidColorBrush(_startColor),
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_projectile);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_projectile is null) return;

        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;

        // Path-dependent easing
        double pathT = _path switch
        {
            "Accelerated" => EasingHelper.EvaluateDouble("ease_in_cubic", t),
            "Linear" => t,
            _ => t, // Parabolic: linear X, parabolic Y
        };

        double x = _from.X + (_to.X - _from.X) * pathT;
        double y = _from.Y + (_to.Y - _from.Y) * pathT;

        // Parabolic arc: offset Y upward at midpoint
        if (_path == "Parabolic")
        {
            double arcHeight = Math.Abs(_to.X - _from.X) * 0.3;
            y -= arcHeight * 4 * t * (1 - t); // peak at t=0.5
        }

        // Scale interpolation
        double scale = _startScale + (_endScale - _startScale) * t;
        double size = 20 * scale;
        _projectile.Width = size;
        _projectile.Height = size;

        Canvas.SetLeft(_projectile, x - size / 2);
        Canvas.SetTop(_projectile, y - size / 2);

        // Color interpolation
        byte r = (byte)(_startColor.R + (_endColor.R - _startColor.R) * t);
        byte g = (byte)(_startColor.G + (_endColor.G - _startColor.G) * t);
        byte b = (byte)(_startColor.B + (_endColor.B - _startColor.B) * t);
        _projectile.Fill = new SolidColorBrush(Color.FromRgb(r, g, b));
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_projectile is not null)
        {
            ctx.EffectLayer.Children.Remove(_projectile);
            _projectile = null;
        }
    }

    private static Color ReadColor(JsonObject? c, byte dr, byte dg, byte db)
    {
        if (c is null) return Color.FromRgb(dr, dg, db);
        byte r = (byte)Math.Clamp((c["r"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte g = (byte)Math.Clamp((c["g"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte b = (byte)Math.Clamp((c["b"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        return Color.FromRgb(r, g, b);
    }
}
