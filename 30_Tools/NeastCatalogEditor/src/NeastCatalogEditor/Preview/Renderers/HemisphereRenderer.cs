using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// HemisphereCtrl: Expanding then collapsing filled ellipse at target.
/// Params: expandDuration, collapseDuration, maxScale (world units), color
/// </summary>
public class HemisphereRenderer : ControllerRenderer
{
    private Ellipse? _sphere;
    private double _expandDuration, _collapseDuration, _maxScale;
    private Point _center;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _expandDuration = data["expandDuration"]?.GetValue<double>() ?? 0.3;
        _collapseDuration = data["collapseDuration"]?.GetValue<double>() ?? 0.2;
        _maxScale = data["maxScale"]?.GetValue<double>() ?? 5.0;
        var color = RendererUtil.ReadColor(data["color"] as JsonObject, 255, 204, 50);

        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        _sphere = new Ellipse
        {
            Width = 0, Height = 0,
            Fill = new RadialGradientBrush(
                Color.FromArgb(180, color.R, color.G, color.B),
                Color.FromArgb(40, color.R, color.G, color.B)),
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_sphere);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_sphere is null) return;

        double ppu = PreviewContext.BASE_PPU;
        double maxPx = _maxScale * ppu;
        _center = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        double scale;
        if (elapsed < _expandDuration)
        {
            double t = _expandDuration > 0 ? elapsed / _expandDuration : 1;
            scale = EasingHelper.EvaluateDouble("ease_out_cubic", t);
        }
        else
        {
            double t = _collapseDuration > 0
                ? Math.Clamp((elapsed - _expandDuration) / _collapseDuration, 0, 1) : 1;
            scale = 1.0 - EasingHelper.EvaluateDouble("ease_in_cubic", t);
        }

        double size = maxPx * scale;
        _sphere.Width = size;
        _sphere.Height = size;
        Canvas.SetLeft(_sphere, _center.X - size / 2);
        Canvas.SetTop(_sphere, _center.Y - size / 2);
        _sphere.Opacity = 0.5 + 0.5 * scale;
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_sphere is not null) { ctx.EffectLayer.Children.Remove(_sphere); _sphere = null; }
    }
}
