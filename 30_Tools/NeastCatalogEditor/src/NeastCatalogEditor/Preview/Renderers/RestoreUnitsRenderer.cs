using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// RestoreUnitsCtrl: Animate unit opacity back to 1.0.
/// Params: duration
/// </summary>
public class RestoreUnitsRenderer : ControllerRenderer
{
    private double _duration;
    private double _startAttackerOpacity;
    private double _startTargetOpacity;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _duration = data["duration"]?.GetValue<double>() ?? 0.3;

        _startAttackerOpacity = ctx.AttackerElement?.Opacity ?? 1.0;
        _startTargetOpacity = ctx.TargetElement?.Opacity ?? 1.0;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        double t = _duration > 0 ? Math.Clamp(elapsed / _duration, 0, 1) : 1;
        double eased = EasingHelper.EvaluateDouble("ease_out_cubic", t);

        if (ctx.AttackerElement is not null)
            ctx.AttackerElement.Opacity = _startAttackerOpacity + (1.0 - _startAttackerOpacity) * eased;
        if (ctx.TargetElement is not null)
            ctx.TargetElement.Opacity = _startTargetOpacity + (1.0 - _startTargetOpacity) * eased;
    }

    public override void Cleanup(PreviewContext ctx)
    {
        if (ctx.AttackerElement is not null)
            ctx.AttackerElement.Opacity = 1.0;
        if (ctx.TargetElement is not null)
            ctx.TargetElement.Opacity = 1.0;
    }
}
