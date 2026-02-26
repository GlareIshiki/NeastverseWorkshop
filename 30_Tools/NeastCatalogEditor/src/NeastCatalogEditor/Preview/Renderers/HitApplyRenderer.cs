using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// HitApplyCtrl: Brief flash on target + "Hit Apply" label.
/// </summary>
public class HitApplyRenderer : ControllerRenderer
{
    private Rectangle? _flash;
    private TextBlock? _label;
    private const double FLASH_DURATION = 0.15;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var screen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        _flash = new Rectangle
        {
            Width = 130, Height = 210,
            Fill = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
            RadiusX = 4, RadiusY = 4,
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_flash, screen.X - 65);
        Canvas.SetTop(_flash, screen.Y - 210);
        ctx.EffectLayer.Children.Add(_flash);

        _label = RendererUtil.CreateLabel(ctx, "Hit Apply",
            Color.FromRgb(0xFF, 0x80, 0x80), screen);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_flash is not null)
            _flash.Opacity = Math.Max(0, 1.0 - elapsed / FLASH_DURATION);
        if (_label is not null && elapsed > FLASH_DURATION)
            _label.Opacity = Math.Max(0, 1.0 - (elapsed - FLASH_DURATION) / 0.2);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_flash is not null) { ctx.EffectLayer.Children.Remove(_flash); _flash = null; }
        if (_label is not null) { ctx.UiLayer.Children.Remove(_label); _label = null; }
    }
}
