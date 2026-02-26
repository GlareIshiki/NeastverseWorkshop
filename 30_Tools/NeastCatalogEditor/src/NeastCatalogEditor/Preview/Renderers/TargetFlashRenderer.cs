using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// TargetFlashCtrl: Color overlay flash on target that fades.
/// Params: color {r,g,b}, duration
/// </summary>
public class TargetFlashRenderer : ControllerRenderer
{
    private Rectangle? _flash;
    private double _duration;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.5;
        var color = RendererUtil.ReadColor(data["color"] as JsonObject, 255, 255, 255);

        _flash = new Rectangle
        {
            Width = 130, Height = 210,
            Fill = new SolidColorBrush(Color.FromArgb(180, color.R, color.G, color.B)),
            RadiusX = 4, RadiusY = 4,
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_flash);
        UpdatePosition(ctx);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_flash is null) return;
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        _flash.Opacity = 1.0 - t;
        UpdatePosition(ctx);
    }

    private void UpdatePosition(PreviewContext ctx)
    {
        if (_flash is null) return;
        var screen = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);
        Canvas.SetLeft(_flash, screen.X - 65);
        Canvas.SetTop(_flash, screen.Y - 210);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_flash is not null) { ctx.EffectLayer.Children.Remove(_flash); _flash = null; }
    }
}
