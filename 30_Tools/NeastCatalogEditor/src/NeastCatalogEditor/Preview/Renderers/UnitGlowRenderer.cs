using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// UnitGlowCtrl: Colored ellipse glow behind a unit.
/// Params: target ("Attacker"|"Target"), color {r,g,b}
/// </summary>
public class UnitGlowRenderer : ControllerRenderer
{
    private Ellipse? _glow;
    private bool _isAttacker;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _isAttacker = (data["target"]?.GetValue<string>() ?? "Attacker") != "Target";
        var color = RendererUtil.ReadColor(data["color"] as JsonObject, 255, 255, 255);

        _glow = new Ellipse
        {
            Width = 160, Height = 220,
            Fill = new RadialGradientBrush(
                Color.FromArgb(120, color.R, color.G, color.B),
                Colors.Transparent),
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_glow);
        UpdatePosition(ctx);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_glow is null) return;
        UpdatePosition(ctx);
        // Gentle pulse
        _glow.Opacity = 0.7 + 0.3 * Math.Sin(elapsed * Math.PI * 3);
    }

    private void UpdatePosition(PreviewContext ctx)
    {
        if (_glow is null) return;
        var worldPos = _isAttacker ? ctx.AttackerWorldPos : ctx.TargetWorldPos;
        var screen = ctx.WorldToScreen(worldPos.X, worldPos.Y);
        Canvas.SetLeft(_glow, screen.X - 80);
        Canvas.SetTop(_glow, screen.Y - 180);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_glow is not null) { ctx.EffectLayer.Children.Remove(_glow); _glow = null; }
    }
}
