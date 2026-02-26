using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// DebrisCtrl: N small ellipses scatter radially from target (or converge if reverse).
/// Params: count, speed (world units/s), duration, color, reverse
/// </summary>
public class DebrisRenderer : ControllerRenderer
{
    private readonly List<Ellipse> _debris = new();
    private double _speed, _duration;
    private bool _reverse;
    private Point _center;
    private double[] _angles = [];
    private double[] _speeds = [];
    private readonly Random _rng = new();

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        int count = data["count"]?.GetValue<int>() ?? 8;
        _speed = data["speed"]?.GetValue<double>() ?? 5.0;
        _duration = data["duration"]?.GetValue<double>() ?? 0.6;
        _reverse = data["reverse"]?.GetValue<bool>() ?? false;
        var color = ReadColor(data["color"] as JsonObject, 204, 153, 77);

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        _angles = new double[count];
        _speeds = new double[count];

        for (int i = 0; i < count; i++)
        {
            _angles[i] = _rng.NextDouble() * Math.PI * 2;
            _speeds[i] = _speed * (0.6 + _rng.NextDouble() * 0.8); // variation

            var size = 4 + _rng.NextDouble() * 6;
            var dot = new Ellipse
            {
                Width = size, Height = size,
                Fill = new SolidColorBrush(Color.FromArgb(220, color.R, color.G, color.B)),
                IsHitTestVisible = false,
            };
            ctx.EffectLayer.Children.Add(dot);
            _debris.Add(dot);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double ppu = PreviewContext.BASE_PPU;

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        for (int i = 0; i < _debris.Count; i++)
        {
            double progress = _reverse ? (1 - t) : t;
            double dist = _speeds[i] * ppu * progress;

            double x = _center.X + Math.Cos(_angles[i]) * dist;
            double y = _center.Y + Math.Sin(_angles[i]) * dist;

            Canvas.SetLeft(_debris[i], x - _debris[i].Width / 2);
            Canvas.SetTop(_debris[i], y - _debris[i].Height / 2);
            _debris[i].Opacity = 1 - t * 0.8;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var d in _debris)
            ctx.EffectLayer.Children.Remove(d);
        _debris.Clear();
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
