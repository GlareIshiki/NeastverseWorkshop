using System.Text.Json.Nodes;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// BloomPulseCtrl: Momentary full-screen brightness pulse.
/// Params: intensity, duration
/// </summary>
public class BloomPulseRenderer : ControllerRenderer
{
    private Rectangle? _overlay;
    private double _intensity, _duration;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _intensity = data["intensity"]?.GetValue<double>() ?? 1.5;
        _duration = data["duration"]?.GetValue<double>() ?? 0.2;

        byte alpha = (byte)Math.Clamp(_intensity * 80, 0, 255);
        _overlay = new Rectangle
        {
            Width = PreviewContext.SCREEN_WIDTH,
            Height = PreviewContext.SCREEN_HEIGHT,
            Fill = new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 230)),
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
        _overlay.Opacity = 1.0 - t;
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_overlay is not null) { ctx.OverlayLayer.Children.Remove(_overlay); _overlay = null; }
    }
}
