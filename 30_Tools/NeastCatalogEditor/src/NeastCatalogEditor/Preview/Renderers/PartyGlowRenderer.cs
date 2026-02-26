using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// PartyGlowCtrl: Colored glow on attacker.
/// Params: color {r,g,b}
/// </summary>
public class PartyGlowRenderer : ControllerRenderer
{
    private Ellipse? _glow;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var color = RendererUtil.ReadColor(data["color"] as JsonObject, 128, 255, 128);
        var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);

        _glow = new Ellipse
        {
            Width = 160, Height = 200,
            Fill = new RadialGradientBrush(
                Color.FromArgb(120, color.R, color.G, color.B), Colors.Transparent),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_glow, screen.X - 80);
        Canvas.SetTop(_glow, screen.Y - 180);
        ctx.EffectLayer.Children.Add(_glow);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_glow is not null)
        {
            _glow.Opacity = 0.6 + 0.4 * Math.Sin(elapsed * Math.PI * 3);
            var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
            Canvas.SetLeft(_glow, screen.X - 80);
            Canvas.SetTop(_glow, screen.Y - 180);
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_glow is not null) { ctx.EffectLayer.Children.Remove(_glow); _glow = null; }
    }
}
