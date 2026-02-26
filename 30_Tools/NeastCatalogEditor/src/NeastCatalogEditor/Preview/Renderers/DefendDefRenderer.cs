using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// DefendDefCtrl: Show defend label.
/// Params: reduction, dodgeChance, reflectRate, counter
/// </summary>
public class DefendDefRenderer : ControllerRenderer
{
    private TextBlock? _label;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var reduction = data["reduction"]?.GetValue<double>() ?? 0.5;
        var screen = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _label = RendererUtil.CreateLabel(ctx, $"Defend {reduction * 100:F0}%",
            Color.FromRgb(0x78, 0x90, 0x9C), screen);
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
