using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ChargeParticlesCtrl: N particles spiral/converge to attacker center.
/// Params: count, radius (world), duration, spiral, color {r,g,b}
/// </summary>
public class ChargeParticlesRenderer : ControllerRenderer
{
    private readonly List<Ellipse> _particles = new();
    private int _count;
    private double _radius, _duration;
    private bool _spiral;
    private Point _center;
    private double[] _angles = [];

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _count = data["count"]?.GetValue<int>() ?? 12;
        _radius = data["radius"]?.GetValue<double>() ?? 3.0;
        _duration = data["duration"]?.GetValue<double>() ?? 0.8;
        _spiral = data["spiral"]?.GetValue<bool>() ?? true;

        var color = ReadColor(data["color"] as JsonObject, 128, 204, 255);
        _center = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _angles = new double[_count];

        for (int i = 0; i < _count; i++)
        {
            _angles[i] = (2 * Math.PI * i) / _count;
            var dot = new Ellipse
            {
                Width = 8, Height = 8,
                Fill = new SolidColorBrush(Color.FromArgb(200, color.R, color.G, color.B)),
                IsHitTestVisible = false,
            };
            ctx.EffectLayer.Children.Add(dot);
            _particles.Add(dot);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double ppu = PreviewContext.BASE_PPU;
        double currentRadius = _radius * ppu * (1 - t);

        // Recalculate center in case camera moved
        _center = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);

        for (int i = 0; i < _particles.Count; i++)
        {
            double angle = _angles[i] + (_spiral ? t * Math.PI * 4 : 0);
            double x = _center.X + Math.Cos(angle) * currentRadius - 4;
            double y = _center.Y + Math.Sin(angle) * currentRadius - 4;
            Canvas.SetLeft(_particles[i], x);
            Canvas.SetTop(_particles[i], y);
            _particles[i].Opacity = 1 - t * 0.5;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var p in _particles)
            ctx.EffectLayer.Children.Remove(p);
        _particles.Clear();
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
