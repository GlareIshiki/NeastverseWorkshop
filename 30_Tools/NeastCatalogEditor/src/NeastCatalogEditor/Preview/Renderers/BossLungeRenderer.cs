using System.Text.Json.Nodes;
using System.Windows;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// BossLungeCtrl: Attacker sprite lunges toward target then returns.
/// Params: distanceRatio (0-1 fraction of attacker→target distance), lungeDuration, returnDuration
/// </summary>
public class BossLungeRenderer : ControllerRenderer
{
    private double _distanceRatio, _lungeDuration, _returnDuration;
    private Point _startPos;
    private Point _lungeTarget;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _distanceRatio = data["distanceRatio"]?.GetValue<double>() ?? 0.15;
        _lungeDuration = data["lungeDuration"]?.GetValue<double>() ?? 0.1;
        _returnDuration = data["returnDuration"]?.GetValue<double>() ?? 0.15;

        _startPos = ctx.AttackerWorldPos;
        double dx = ctx.TargetWorldPos.X - ctx.AttackerWorldPos.X;
        double dy = ctx.TargetWorldPos.Y - ctx.AttackerWorldPos.Y;
        _lungeTarget = new Point(
            _startPos.X + dx * _distanceRatio,
            _startPos.Y + dy * _distanceRatio);
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed < _lungeDuration)
        {
            // Lunge forward
            double t = _lungeDuration > 0 ? elapsed / _lungeDuration : 1;
            double eased = EasingHelper.EvaluateDouble("ease_out_cubic", t);
            ctx.AttackerWorldPos = new Point(
                _startPos.X + (_lungeTarget.X - _startPos.X) * eased,
                _startPos.Y + (_lungeTarget.Y - _startPos.Y) * eased);
        }
        else
        {
            // Return
            double returnElapsed = elapsed - _lungeDuration;
            double t = _returnDuration > 0 ? Math.Clamp(returnElapsed / _returnDuration, 0, 1) : 1;
            double eased = EasingHelper.EvaluateDouble("ease_in_out_cubic", t);
            ctx.AttackerWorldPos = new Point(
                _lungeTarget.X + (_startPos.X - _lungeTarget.X) * eased,
                _lungeTarget.Y + (_startPos.Y - _lungeTarget.Y) * eased);
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        ctx.AttackerWorldPos = _startPos;
    }
}
