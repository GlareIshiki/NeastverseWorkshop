using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// AoEEffectCtrl: Expanding dot waves from target center.
/// Params: element ("Fire"|"Ice"|etc.), duration, waveInterval, count
/// </summary>
public class AoEEffectRenderer : ControllerRenderer
{
    private readonly List<Ellipse> _dots = new();
    private double _duration, _waveInterval;
    private int _count;
    private Point _center;
    private double[] _angles = [];
    private double[] _delays = [];
    private Color _color;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var element = data["element"]?.GetValue<string>() ?? "Fire";
        _duration = data["duration"]?.GetValue<double>() ?? 1.0;
        _waveInterval = data["waveInterval"]?.GetValue<double>() ?? 0.1;
        _count = data["count"]?.GetValue<int>() ?? 20;

        _color = element switch
        {
            "Ice" => Color.FromRgb(100, 200, 255),
            "Lightning" => Color.FromRgb(255, 255, 100),
            "Wind" => Color.FromRgb(100, 255, 180),
            "Earth" => Color.FromRgb(180, 140, 80),
            "Dark" => Color.FromRgb(160, 80, 200),
            "Light" => Color.FromRgb(255, 255, 200),
            _ => Color.FromRgb(255, 120, 40), // Fire
        };

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        var rng = new Random();
        _angles = new double[_count];
        _delays = new double[_count];

        for (int i = 0; i < _count; i++)
        {
            _angles[i] = rng.NextDouble() * Math.PI * 2;
            _delays[i] = (i / (double)_count) * _waveInterval * _count * 0.3;

            var dot = new Ellipse
            {
                Width = 8, Height = 8,
                Fill = new SolidColorBrush(Color.FromArgb(200, _color.R, _color.G, _color.B)),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
            };
            ctx.EffectLayer.Children.Add(dot);
            _dots.Add(dot);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double ppu = PreviewContext.BASE_PPU;
        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        for (int i = 0; i < _dots.Count; i++)
        {
            double localTime = elapsed - _delays[i];
            if (localTime < 0) { _dots[i].Visibility = Visibility.Collapsed; continue; }

            _dots[i].Visibility = Visibility.Visible;
            double t = Math.Clamp(localTime / (_duration * 0.5), 0, 1);
            double dist = t * 3.0 * ppu;
            double x = _center.X + Math.Cos(_angles[i]) * dist;
            double y = _center.Y + Math.Sin(_angles[i]) * dist;
            Canvas.SetLeft(_dots[i], x - 4);
            Canvas.SetTop(_dots[i], y - 4);
            _dots[i].Opacity = 1.0 - t;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var d in _dots) ctx.EffectLayer.Children.Remove(d);
        _dots.Clear();
    }
}
