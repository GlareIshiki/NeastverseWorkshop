using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// CutInCtrl: Diagonal color band with portrait placeholder.
/// Params: angle
/// </summary>
public class CutInRenderer : ControllerRenderer
{
    private Rectangle? _band;
    private TextBlock? _label;
    private const double ANIM_DURATION = 0.3;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        var angle = data["angle"]?.GetValue<double>() ?? 0;

        _band = new Rectangle
        {
            Width = PreviewContext.SCREEN_WIDTH * 1.5,
            Height = 200,
            Fill = new SolidColorBrush(Color.FromArgb(200, 30, 30, 60)),
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(-15 + angle),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_band, -200);
        Canvas.SetTop(_band, PreviewContext.SCREEN_CENTER_Y - 100);
        ctx.OverlayLayer.Children.Add(_band);

        _label = new TextBlock
        {
            Text = "CUT-IN",
            FontSize = 48,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
            IsHitTestVisible = false,
        };
        Canvas.SetLeft(_label, PreviewContext.SCREEN_CENTER_X - 80);
        Canvas.SetTop(_label, PreviewContext.SCREEN_CENTER_Y - 30);
        ctx.OverlayLayer.Children.Add(_label);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed < ANIM_DURATION)
        {
            double t = elapsed / ANIM_DURATION;
            double eased = EasingHelper.EvaluateDouble("ease_out_back", t);
            if (_band is not null) _band.Opacity = eased;
            if (_label is not null) _label.Opacity = eased;
        }
        else
        {
            double fadeT = Math.Clamp((elapsed - ANIM_DURATION) / 0.2, 0, 1);
            double opacity = 1.0 - fadeT;
            if (_band is not null) _band.Opacity = opacity;
            if (_label is not null) _label.Opacity = opacity;
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_band is not null) { ctx.OverlayLayer.Children.Remove(_band); _band = null; }
        if (_label is not null) { ctx.OverlayLayer.Children.Remove(_label); _label = null; }
    }
}
