using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// WeatherCtrl: Particles falling from above across the screen.
/// Params: weatherType ("Rain"|"Snow"|"Ash"), duration, intensity (0-1)
/// </summary>
public class WeatherRenderer : ControllerRenderer
{
    private readonly List<Ellipse> _particles = new();
    private double _duration;
    private double[] _x = [], _speed = [], _size = [];
    private readonly Random _rng = new();

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var weatherType = data["weatherType"]?.GetValue<string>() ?? "Rain";
        _duration = data["duration"]?.GetValue<double>() ?? 2.0;
        var intensity = data["intensity"]?.GetValue<double>() ?? 0.7;

        int count = (int)(30 * intensity);
        var color = weatherType switch
        {
            "Snow" => Color.FromArgb(180, 220, 230, 255),
            "Ash" => Color.FromArgb(150, 100, 80, 60),
            _ => Color.FromArgb(120, 180, 200, 255), // Rain
        };

        _x = new double[count];
        _speed = new double[count];
        _size = new double[count];

        for (int i = 0; i < count; i++)
        {
            _x[i] = _rng.NextDouble() * PreviewContext.SCREEN_WIDTH;
            _speed[i] = 400 + _rng.NextDouble() * 600;
            if (weatherType == "Snow") _speed[i] *= 0.3;
            _size[i] = weatherType == "Rain" ? 2 + _rng.NextDouble() * 2 : 3 + _rng.NextDouble() * 4;

            var p = new Ellipse
            {
                Width = _size[i],
                Height = weatherType == "Rain" ? _size[i] * 3 : _size[i],
                Fill = new SolidColorBrush(color),
                IsHitTestVisible = false,
            };
            ctx.EffectLayer.Children.Add(p);
            _particles.Add(p);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double fadeOut = elapsed > _duration - 0.3
            ? Math.Clamp((_duration - elapsed) / 0.3, 0, 1) : 1.0;

        for (int i = 0; i < _particles.Count; i++)
        {
            double y = (elapsed * _speed[i]) % (PreviewContext.SCREEN_HEIGHT + 40) - 20;
            Canvas.SetLeft(_particles[i], _x[i]);
            Canvas.SetTop(_particles[i], y);
            _particles[i].Opacity = fadeOut;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        foreach (var p in _particles) ctx.EffectLayer.Children.Remove(p);
        _particles.Clear();
    }
}
