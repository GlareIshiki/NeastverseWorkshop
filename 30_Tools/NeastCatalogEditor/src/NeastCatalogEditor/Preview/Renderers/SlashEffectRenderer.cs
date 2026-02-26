using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// SlashEffectCtrl: Diagonal slash line at target that fades.
/// Params: isCritical (wider/brighter if true)
/// </summary>
public class SlashEffectRenderer : ControllerRenderer
{
    private Line? _slash;
    private const double SLASH_DURATION = 0.25;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        bool isCritical = data["isCritical"]?.GetValue<bool>() ?? false;
        var screen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        double size = isCritical ? 160 : 100;
        _slash = new Line
        {
            X1 = screen.X - size / 2, Y1 = screen.Y - size,
            X2 = screen.X + size / 2, Y2 = screen.Y,
            Stroke = new SolidColorBrush(isCritical
                ? Color.FromArgb(255, 255, 220, 80)
                : Color.FromArgb(230, 255, 255, 255)),
            StrokeThickness = isCritical ? 6 : 3,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_slash);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_slash is null) return;
        double t = Math.Clamp(elapsed / SLASH_DURATION, 0, 1);
        _slash.Opacity = 1.0 - t;
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_slash is not null) { ctx.EffectLayer.Children.Remove(_slash); _slash = null; }
    }
}
