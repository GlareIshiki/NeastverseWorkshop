using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// WeaknessPopupCtrl: Colored circle floating up above target with element label.
/// Params: atkElement, defElement, duration
/// </summary>
public class WeaknessPopupRenderer : ControllerRenderer
{
    private Ellipse? _circle;
    private TextBlock? _label;
    private double _duration;
    private Point _baseScreen;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var atkElement = data["atkElement"]?.GetValue<string>() ?? "Fire";
        _duration = data["duration"]?.GetValue<double>() ?? 0.8;

        var color = ElementColor(atkElement);
        _baseScreen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        _circle = new Ellipse
        {
            Width = 36, Height = 36,
            Fill = new SolidColorBrush(Color.FromArgb(200, color.R, color.G, color.B)),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_circle, _baseScreen.X - 18);
        Canvas.SetTop(_circle, _baseScreen.Y - 220);
        ctx.EffectLayer.Children.Add(_circle);

        _label = new TextBlock
        {
            Text = $"WEAK",
            FontSize = 14, FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_label, _baseScreen.X - 22);
        Canvas.SetTop(_label, _baseScreen.Y - 250);
        ctx.UiLayer.Children.Add(_label);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double yOffset = -t * 60; // float upward

        if (_circle is not null)
        {
            Canvas.SetTop(_circle, _baseScreen.Y - 220 + yOffset);
            _circle.Opacity = t > 0.6 ? (1.0 - (t - 0.6) / 0.4) : 1.0;
        }
        if (_label is not null)
        {
            Canvas.SetTop(_label, _baseScreen.Y - 250 + yOffset);
            _label.Opacity = t > 0.6 ? (1.0 - (t - 0.6) / 0.4) : 1.0;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_circle is not null) { ctx.EffectLayer.Children.Remove(_circle); _circle = null; }
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }

    private static Color ElementColor(string element) => element switch
    {
        "Fire" => Color.FromRgb(255, 80, 40),
        "Ice" => Color.FromRgb(80, 180, 255),
        "Lightning" => Color.FromRgb(255, 255, 60),
        "Wind" => Color.FromRgb(80, 220, 140),
        "Earth" => Color.FromRgb(180, 130, 60),
        "Dark" => Color.FromRgb(140, 60, 180),
        "Light" => Color.FromRgb(255, 240, 180),
        _ => Color.FromRgb(200, 200, 200),
    };
}
