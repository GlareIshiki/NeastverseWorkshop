using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ShockwaveCtrl: Expanding stroke-only ellipse at target with fade.
/// Params: color, maxRadius (world units), duration
/// </summary>
public class ShockwaveRenderer : ControllerRenderer
{
    private Ellipse? _ring;
    private double _maxRadius, _duration;
    private Point _center;
    private Color _color;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _maxRadius = data["maxRadius"]?.GetValue<double>() ?? 5.0;
        _duration = data["duration"]?.GetValue<double>() ?? 0.5;
        _color = ReadColor(data["color"] as JsonObject, 255, 255, 255);

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        _ring = new Ellipse
        {
            Width = 0, Height = 0,
            Fill = Brushes.Transparent,
            Stroke = new SolidColorBrush(_color),
            StrokeThickness = 4,
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_ring);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_ring is null) return;

        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble("ease_out_cubic", t);

        double ppu = PreviewContext.BASE_PPU;
        double radius = _maxRadius * ppu * eased;
        double size = radius * 2;

        _ring.Width = size;
        _ring.Height = size;
        _ring.StrokeThickness = Math.Max(1, 4 * (1 - t));
        _ring.Opacity = 1 - t;

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        Canvas.SetLeft(_ring, _center.X - radius);
        Canvas.SetTop(_ring, _center.Y - radius);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_ring is not null)
        {
            ctx.EffectLayer.Children.Remove(_ring);
            _ring = null;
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
