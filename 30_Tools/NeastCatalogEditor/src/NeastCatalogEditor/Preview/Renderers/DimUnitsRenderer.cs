using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// DimUnitsCtrl: Reduce unit sprite opacity (instant).
/// Params: brightness (0.0 = invisible, 1.0 = full)
/// </summary>
public class DimUnitsRenderer : ControllerRenderer
{
    private double _brightness;
    private double _prevAttackerOpacity = 1.0;
    private double _prevTargetOpacity = 1.0;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _brightness = data["brightness"]?.GetValue<double>() ?? 0.3;

        // Save previous opacities
        if (ctx.AttackerElement is not null)
            _prevAttackerOpacity = ctx.AttackerElement.Opacity;
        if (ctx.TargetElement is not null)
            _prevTargetOpacity = ctx.TargetElement.Opacity;

        // Apply dim
        if (ctx.AttackerElement is not null)
            ctx.AttackerElement.Opacity = _brightness;
        if (ctx.TargetElement is not null)
            ctx.TargetElement.Opacity = _brightness;
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed) { }

    public override void Cleanup(PreviewContext ctx)
    {
        // Don't restore here — RestoreUnitsCtrl handles that
    }
}
