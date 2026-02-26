using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// BeamCtrl: 3-layer beam (core/glow/outer) extending from attacker to target.
/// Params: extendDuration, sustainDuration, coreColor, glowColor, outerColor
/// </summary>
public class BeamRenderer : ControllerRenderer
{
    private Rectangle? _outer, _glow, _core;
    private double _extendDuration, _sustainDuration;
    private Point _from, _to;
    private double _angle;
    private double _fullLength;
    private const double CORE_HEIGHT = 12;
    private const double GLOW_HEIGHT = 32;
    private const double OUTER_HEIGHT = 56;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _extendDuration = data["extendDuration"]?.GetValue<double>() ?? 0.2;
        _sustainDuration = data["sustainDuration"]?.GetValue<double>() ?? 0.5;

        var coreColor = ReadColor(data["coreColor"] as JsonObject, 255, 255, 255, 255);
        var glowColor = ReadColor(data["glowColor"] as JsonObject, 153, 204, 255, 128);
        var outerColor = ReadColor(data["outerColor"] as JsonObject, 102, 153, 255, 64);

        _from = ctx.WorldToScreen(ctx.AttackerWorldPos.X, ctx.AttackerWorldPos.Y);
        _to = ctx.WorldToScreen(ctx.TargetWorldPos.X, ctx.TargetWorldPos.Y);

        double dx = _to.X - _from.X;
        double dy = _to.Y - _from.Y;
        _fullLength = Math.Sqrt(dx * dx + dy * dy);
        _angle = Math.Atan2(dy, dx) * 180 / Math.PI;

        _outer = CreateBeamLayer(OUTER_HEIGHT, outerColor);
        _glow = CreateBeamLayer(GLOW_HEIGHT, glowColor);
        _core = CreateBeamLayer(CORE_HEIGHT, coreColor);

        ctx.EffectLayer.Children.Add(_outer);
        ctx.EffectLayer.Children.Add(_glow);
        ctx.EffectLayer.Children.Add(_core);

        PositionLayers(0);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double totalDuration = _extendDuration + _sustainDuration;

        if (elapsed < _extendDuration)
        {
            // Extending phase
            double t = _extendDuration > 0 ? elapsed / _extendDuration : 1;
            double eased = EasingHelper.EvaluateDouble("ease_out_cubic", t);
            PositionLayers(_fullLength * eased);
            SetOpacity(1.0);
        }
        else if (elapsed < totalDuration)
        {
            // Sustain phase
            PositionLayers(_fullLength);
            // Slight pulse
            double sustainT = (elapsed - _extendDuration) / _sustainDuration;
            double pulse = 0.85 + 0.15 * Math.Sin(sustainT * Math.PI * 4);
            SetOpacity(pulse);
        }
        else
        {
            // Fade out
            double fadeT = Math.Clamp((elapsed - totalDuration) / 0.15, 0, 1);
            SetOpacity(1.0 - fadeT);
        }
    }

    private void PositionLayers(double length)
    {
        PositionLayer(_outer, OUTER_HEIGHT, length);
        PositionLayer(_glow, GLOW_HEIGHT, length);
        PositionLayer(_core, CORE_HEIGHT, length);
    }

    private void PositionLayer(Rectangle? rect, double height, double length)
    {
        if (rect is null) return;
        rect.Width = Math.Max(length, 1);
        Canvas.SetLeft(rect, _from.X);
        Canvas.SetTop(rect, _from.Y - height / 2);
        rect.RenderTransformOrigin = new Point(0, 0.5);
        rect.RenderTransform = new RotateTransform(_angle, 0, height / 2);
    }

    private void SetOpacity(double opacity)
    {
        if (_outer is not null) _outer.Opacity = opacity;
        if (_glow is not null) _glow.Opacity = opacity;
        if (_core is not null) _core.Opacity = opacity;
    }

    private static Rectangle CreateBeamLayer(double height, Color color) => new()
    {
        Width = 1,
        Height = height,
        Fill = new SolidColorBrush(color),
        IsHitTestVisible = false,
        RadiusX = height / 2,
        RadiusY = height / 2,
    };

    public override void Cleanup(PreviewContext ctx)
    {
        Remove(ctx, ref _outer);
        Remove(ctx, ref _glow);
        Remove(ctx, ref _core);
    }

    private static void Remove(PreviewContext ctx, ref Rectangle? r)
    {
        if (r is not null) { ctx.EffectLayer.Children.Remove(r); r = null; }
    }

    private static Color ReadColor(JsonObject? c, byte dr, byte dg, byte db, byte da)
    {
        if (c is null) return Color.FromArgb(da, dr, dg, db);
        byte r = (byte)Math.Clamp((c["r"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte g = (byte)Math.Clamp((c["g"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte b = (byte)Math.Clamp((c["b"]?.GetValue<double>() ?? 0) * 255, 0, 255);
        byte a = (byte)Math.Clamp((c["a"]?.GetValue<double>() ?? 1) * 255, 0, 255);
        return Color.FromArgb(a, r, g, b);
    }
}
