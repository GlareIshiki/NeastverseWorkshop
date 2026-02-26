using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// PartyHealCtrl: Green glow on attacker + heal label.
/// Params: hpPercent, mpPercent
/// </summary>
public class PartyHealRenderer : ControllerRenderer
{
    private Ellipse? _glow;
    private TextBlock? _label;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var hpPercent = data["hpPercent"]?.GetValue<double>() ?? 0.25;
        var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);

        _glow = new Ellipse
        {
            Width = 160, Height = 200,
            Fill = new RadialGradientBrush(
                Color.FromArgb(100, 80, 255, 120), Colors.Transparent),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_glow, screen.X - 80);
        Canvas.SetTop(_glow, screen.Y - 180);
        ctx.EffectLayer.Children.Add(_glow);

        var text = $"Party Heal {hpPercent * 100:F0}%";
        _label = RendererUtil.CreateLabel(ctx, text,
            Color.FromRgb(0x66, 0xBB, 0x6A), screen, -20);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_glow is not null)
            _glow.Opacity = Math.Max(0, 0.8 - elapsed * 1.5);
        if (_label is not null && elapsed > 0.3)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - 0.3) / 0.3);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_glow is not null) { ctx.EffectLayer.Children.Remove(_glow); _glow = null; }
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
