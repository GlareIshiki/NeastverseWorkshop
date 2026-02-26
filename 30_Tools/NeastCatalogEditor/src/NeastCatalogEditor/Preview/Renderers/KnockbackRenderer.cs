using System.Text.Json.Nodes;
using System.Windows;

namespace NeastCatalogEditor.Preview.Renderers;

/// <summary>
/// KnockbackCtrl: Target sprite knocked back briefly then returns.
/// Fixed distance/duration for now (matching Unity hardcoded values).
/// </summary>
public class KnockbackRenderer : ControllerRenderer
{
    private Point _startPos;
    private Point _knockbackTarget;
    private const double KNOCKBACK_DISTANCE = 0.5; // world units
    private const double KNOCKBACK_DURATION = 0.08;
    private const double RETURN_DURATION = 0.12;

    public override void OnStart(PreviewContext ctx, JsonObject data)
    {
        _startPos = ctx.TargetWorldPos;

        // Knock back away from attacker
        double dx = ctx.TargetWorldPos.X - ctx.AttackerWorldPos.X;
        double dy = ctx.TargetWorldPos.Y - ctx.AttackerWorldPos.Y;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist > 0)
        {
            _knockbackTarget = new Point(
                _startPos.X + (dx / dist) * KNOCKBACK_DISTANCE,
                _startPos.Y + (dy / dist) * KNOCKBACK_DISTANCE);
        }
        else
        {
            _knockbackTarget = new Point(_startPos.X + KNOCKBACK_DISTANCE, _startPos.Y);
        }
    }

    public override void OnUpdate(PreviewContext ctx, double elapsed)
    {
        if (elapsed < KNOCKBACK_DURATION)
        {
            double t = elapsed / KNOCKBACK_DURATION;
            ctx.TargetWorldPos = new Point(
                _startPos.X + (_knockbackTarget.X - _startPos.X) * t,
                _startPos.Y + (_knockbackTarget.Y - _startPos.Y) * t);
        }
        else
        {
            double returnT = Math.Clamp((elapsed - KNOCKBACK_DURATION) / RETURN_DURATION, 0, 1);
            double eased = EasingHelper.EvaluateDouble("ease_out_cubic", returnT);
            ctx.TargetWorldPos = new Point(
                _knockbackTarget.X + (_startPos.X - _knockbackTarget.X) * eased,
                _knockbackTarget.Y + (_startPos.Y - _knockbackTarget.Y) * eased);
        }
    }

    public override void Cleanup(PreviewContext ctx)
    {
        ctx.TargetWorldPos = _startPos;
    }
}
