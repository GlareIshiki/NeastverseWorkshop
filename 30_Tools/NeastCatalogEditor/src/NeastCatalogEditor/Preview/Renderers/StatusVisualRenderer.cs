using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// StatusVisualCtrl: Pulsing colored circle above unit.
/// Params: effectType ("AtkUp"|"DefUp"|"SpdUp"|etc.), duration, targetIsAttacker
/// </summary>
public class StatusVisualRenderer : ControllerRenderer
{
    private Ellipse? _indicator;
    private TextBlock? _label;
    private bool _isAttacker;
    private double _duration;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var effectType = data["effectType"]?.GetValue<string>() ?? "AtkUp";
        _duration = data["duration"]?.GetValue<double>() ?? 1.0;
        _isAttacker = !(data["targetIsAttacker"]?.GetValue<bool>() ?? false);
        // note: targetIsAttacker=false means apply to target (enemy)

        var color = effectType switch
        {
            "AtkUp" => Color.FromRgb(255, 80, 80),
            "DefUp" => Color.FromRgb(80, 140, 255),
            "SpdUp" => Color.FromRgb(80, 255, 120),
            "AtkDown" => Color.FromRgb(180, 60, 60),
            "DefDown" => Color.FromRgb(60, 100, 180),
            _ => Color.FromRgb(200, 200, 200),
        };

        _indicator = new Ellipse
        {
            Width = 28, Height = 28,
            Fill = new SolidColorBrush(Color.FromArgb(180, color.R, color.G, color.B)),
            Stroke = new SolidColorBrush(Color.FromArgb(100, 255, 255, 255)),
            StrokeThickness = 1,
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_indicator);

        _label = new TextBlock
        {
            Text = effectType.Replace("Up", "↑").Replace("Down", "↓"),
            FontSize = 14, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Colors.White),
            IsHitTestVisible = false,
        };
        ctx.UiLayer.Children.Add(_label);

        UpdatePosition(ctx);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_indicator is null) return;
        UpdatePosition(ctx);
        double pulse = 0.7 + 0.3 * Math.Sin(elapsed * Math.PI * 4);
        _indicator.Opacity = pulse;
        // Float upward slightly
        double yOffset = -elapsed * 20;
        if (_indicator is not null)
            Canvas.SetTop(_indicator, Canvas.GetTop(_indicator) + yOffset * 0.02);

        double fadeT = Math.Clamp(elapsed / _duration, 0, 1);
        if (fadeT > 0.7)
        {
            double fade = (fadeT - 0.7) / 0.3;
            if (_indicator is not null) _indicator.Opacity *= (1 - fade);
            if (_label is not null) _label.Opacity = 1 - fade;
        }
    }

    private void UpdatePosition(PreviewContext ctx)
    {
        var pos = _isAttacker ? ctx.TargetWorldPos : ctx.AttackerWorldPos;
        var screen = ctx.WorldToScreen(pos.X, pos.Y);
        if (_indicator is not null)
        {
            Canvas.SetLeft(_indicator, screen.X - 14);
            Canvas.SetTop(_indicator, screen.Y - 230);
        }
        if (_label is not null)
        {
            Canvas.SetLeft(_label, screen.X - 20);
            Canvas.SetTop(_label, screen.Y - 260);
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_indicator is not null) { ctx.EffectLayer.Children.Remove(_indicator); _indicator = null; }
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
