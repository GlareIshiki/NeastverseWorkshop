using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// AnimCtrl: Show animation type label.
/// Params: animationType
/// </summary>
public class AnimRenderer : ControllerRenderer
{
    private TextBlock? _label;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var animType = data["animationType"]?.GetValue<string>() ?? "Attack";
        var yOffset = ctx.UiLayer.Children.Count * 24;

        _label = new TextBlock
        {
            Text = $"Anim: {animType}",
            FontSize = 16,
            Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xA7, 0x26)),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_label, 20);
        Canvas.SetTop(_label, PreviewContext.SCREEN_HEIGHT - 60 - yOffset);
        ctx.UiLayer.Children.Add(_label);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_label is not null && elapsed > 0.2)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - 0.2) * 3);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
