using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// HealDefCtrl: Show heal label.
/// Params: percent
/// </summary>
public class HealDefRenderer : ControllerRenderer
{
    private TextBlock? _label;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var percent = data["percent"]?.GetValue<double>() ?? 0.25;
        var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _label = RendererUtil.CreateLabel(ctx, $"Heal {percent * 100:F0}%",
            Color.FromRgb(0x66, 0xBB, 0x6A), screen);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_label is not null && elapsed > 0.3)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - 0.3) / 0.3);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
