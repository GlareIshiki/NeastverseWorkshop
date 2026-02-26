using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ScreenFlashCtrl: Full-screen color overlay that fades out.
/// Params: color {r,g,b,a}, duration
/// </summary>
public class ScreenFlashRenderer : ControllerRenderer
{
    private Rectangle? _overlay;
    private double _duration;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.2;

        byte r = 255, g = 255, b = 255;
        double a = 1.0;
        if (data["color"] is JsonObject color)
        {
            r = (byte)Math.Clamp((color["r"]?.GetValue<double>() ?? 1.0) * 255, 0, 255);
            g = (byte)Math.Clamp((color["g"]?.GetValue<double>() ?? 1.0) * 255, 0, 255);
            b = (byte)Math.Clamp((color["b"]?.GetValue<double>() ?? 1.0) * 255, 0, 255);
            a = color["a"]?.GetValue<double>() ?? 1.0;
        }

        _overlay = new Rectangle
        {
            Width = PreviewContext.SCREEN_WIDTH,
            Height = PreviewContext.SCREEN_HEIGHT,
            Fill = new SolidColorBrush(Color.FromRgb(r, g, b)),
            Opacity = a,
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_overlay, 0);
        Canvas.SetTop(_overlay, 0);
        ctx.OverlayLayer.Children.Add(_overlay);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_overlay is null) return;
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        _overlay.Opacity = Math.Max(0, 1.0 - t);
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_overlay is not null)
        {
            ctx.OverlayLayer.Children.Remove(_overlay);
            _overlay = null;
        }
    }
}
