using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// HitDefCtrl: Show damage definition label on UI layer.
/// Params: multiplier, element, canCrit, canEvade, deferApply
/// </summary>
public class HitDefRenderer : ControllerRenderer
{
    private TextBlock? _label;
    private const double DISPLAY_DURATION = 0.4;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var mult = data["multiplier"]?.GetValue<double>() ?? 1.0;
        var element = data["element"]?.GetValue<string>() ?? "None";
        var defer = data["deferApply"]?.GetValue<bool>() ?? false;

        var text = $"Hit ×{mult:F1}";
        if (element != "None") text += $" {element}";
        if (defer) text += " [defer]";

        var screen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        _label = RendererUtil.CreateLabel(ctx, text,
            Color.FromRgb(0xEF, 0x53, 0x50), screen);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_label is null) return;
        if (elapsed > DISPLAY_DURATION * 0.6)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - DISPLAY_DURATION * 0.6) / (DISPLAY_DURATION * 0.4));
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
