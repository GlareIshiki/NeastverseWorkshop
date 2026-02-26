using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// ChargeBallCtrl: Growing ellipse at attacker center with color interpolation.
/// Params: duration, maxScale, rotate, startColor, endColor
/// </summary>
public class ChargeBallRenderer : ControllerRenderer
{
    private Ellipse? _ball;
    private double _duration, _maxScale;
    private bool _rotate;
    private Color _startColor, _endColor;
    private Point _center;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.8;
        _maxScale = data["maxScale"]?.GetValue<double>() ?? 2.0;
        _rotate = data["rotate"]?.GetValue<bool>() ?? false;
        _startColor = ReadColor(data["startColor"] as JsonObject, 128, 204, 255);
        _endColor = ReadColor(data["endColor"] as JsonObject, 255, 255, 255);

        _center = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);

        _ball = new Ellipse
        {
            Width = 0, Height = 0,
            Fill = new SolidColorBrush(_startColor),
            Opacity = 0.8,
            IsHitTestVisible = false,
        };
        ctx.EffectLayer.Children.Add(_ball);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (_ball is null) return;

        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble("ease_out_cubic", t);

        double ppu = PreviewContext.BASE_PPU;
        double size = _maxScale * ppu * eased;
        _ball.Width = size;
        _ball.Height = size;

        _center = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        Canvas.SetLeft(_ball, _center.X - size / 2);
        Canvas.SetTop(_ball, _center.Y - size / 2);

        // Color interpolation
        byte r = (byte)(_startColor.R + (_endColor.R - _startColor.R) * t);
        byte g = (byte)(_startColor.G + (_endColor.G - _startColor.G) * t);
        byte b = (byte)(_startColor.B + (_endColor.B - _startColor.B) * t);
        _ball.Fill = new SolidColorBrush(Color.FromRgb(r, g, b));
        _ball.Opacity = 0.8 - t * 0.3;

        if (_rotate)
        {
            _ball.RenderTransformOrigin = new Point(0.5, 0.5);
            _ball.RenderTransform = new RotateTransform(elapsed * 360);
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (_ball is not null)
        {
            ctx.EffectLayer.Children.Remove(_ball);
            _ball = null;
        }
    }

    private static Color ReadColor(JsonObject? c, byte dr, byte dg, byte db)
    {
        if (c is null) return Color.FromRgb(dr, dg, db);
        byte r = (byte)Math.Clamp((c["r"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte g = (byte)Math.Clamp((c["g"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte b = (byte)Math.Clamp((c["b"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        return Color.FromRgb(r, g, b);
    }
}
