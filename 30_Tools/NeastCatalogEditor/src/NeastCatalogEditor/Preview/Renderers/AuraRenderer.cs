using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// AuraCtrl: Gradient ellipse aura behind unit with pulse.
/// Params: auraType ("PowerUp"|"Defense"|etc.), targetIsAttacker
/// </summary>
public class AuraRenderer : ControllerRenderer
{
    private Ellipse? _aura;
    private bool _isAttacker;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _isAttacker = data["targetIsAttacker"]?.GetValue<bool>() ?? true;
        var auraType = data["auraType"]?.GetValue<string>() ?? "PowerUp";

        var color = auraType switch
        {
            "Defense" => Color.FromArgb(100, 80, 180, 255),
            "Speed" => Color.FromArgb(100, 255, 255, 80),
            "Heal" => Color.FromArgb(100, 80, 255, 120),
            _ => Color.FromArgb(100, 255, 100, 80), // PowerUp
        };

        _aura = new Ellipse
        {
            Width = 180, Height = 240,
            Fill = new RadialGradientBrush(color, Colors.Transparent),
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_aura);
        UpdatePosition(ctx);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_aura is null) return;
        UpdatePosition(ctx);
        double pulse = 0.6 + 0.4 * Math.Sin(elapsed * Math.PI * 2);
        _aura.Opacity = pulse;
        double scale = 1.0 + 0.05 * Math.Sin(elapsed * Math.PI * 3);
        _aura.RenderTransformOrigin = new Point(0.5, 0.5);
        _aura.RenderTransform = new ScaleTransform(scale, scale);
    }

    private void UpdatePosition(PreviewContext ctx)
    {
        if (_aura is null) return;
        var pos = _isAttacker ? ctx.AttackerWorldPos : ctx.TargetWorldPos;
        var screen = ctx.WorldToScreen(pos.X, pos.Y);
        Canvas.SetLeft(_aura, screen.X - 90);
        Canvas.SetTop(_aura, screen.Y - 200);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_aura is not null) { ctx.EffectLayer.Children.Remove(_aura); _aura = null; }
    }
}
