using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// MeteorRainCtrl: Meteors falling from above toward target area sequentially.
/// Params: count, interval (seconds between meteors), color
/// </summary>
public class MeteorRainRenderer : ControllerRenderer
{
    private readonly List<Ellipse> _meteors = new();
    private int _count;
    private double _interval;
    private Color _color;
    private Point _targetScreen;
    private double[] _offsetX = [];
    private readonly Random _rng = new();
    private const double FALL_DURATION = 0.25;
    private const double FALL_HEIGHT = 400; // screen pixels

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _count = data["count"]?.GetValue<int>() ?? 5;
        _interval = data["interval"]?.GetValue<double>() ?? 0.15;
        _color = ReadColor(data["color"] as JsonObject, 255, 102, 26);

        _targetScreen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        _offsetX = new double[_count];

        for (int i = 0; i < _count; i++)
        {
            _offsetX[i] = (_rng.NextDouble() * 2 - 1) * 80; // random horizontal spread

            var meteor = new Ellipse
            {
                Width = 14, Height = 14,
                Fill = new SolidColorBrush(Color.FromArgb(220, _color.R, _color.G, _color.B)),
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
            };
            ctx.EffectLayer.Children.Add(meteor);
            _meteors.Add(meteor);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        _targetScreen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        for (int i = 0; i < _meteors.Count; i++)
        {
            double startTime = i * _interval;
            double localTime = elapsed - startTime;

            if (localTime < 0)
            {
                _meteors[i].Visibility = Visibility.Collapsed;
                continue;
            }

            _meteors[i].Visibility = Visibility.Visible;
            double t = Math.Clamp(localTime / FALL_DURATION, 0, 1);
            double eased = EasingHelper.EvaluateDouble("ease_in_cubic", t);

            double x = _targetScreen.X + _offsetX[i];
            double startY = _targetScreen.Y - FALL_HEIGHT;
            double y = startY + FALL_HEIGHT * eased;

            Canvas.SetLeft(_meteors[i], x - 7);
            Canvas.SetTop(_meteors[i], y - 7);

            // Fade after landing
            if (t >= 1.0)
            {
                double fadeT = Math.Clamp((localTime - FALL_DURATION) / 0.15, 0, 1);
                _meteors[i].Opacity = 1 - fadeT;
            }
            else
            {
                _meteors[i].Opacity = 1.0;
            }
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var m in _meteors)
            ctx.EffectLayer.Children.Remove(m);
        _meteors.Clear();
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
