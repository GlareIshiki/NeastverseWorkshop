namespace NeastCatalogEditor.Preview;

/// <summary>
/// Port of EasingUtil from Unity battle effects.
/// 20 easing functions for camera/effect animations.
/// </summary>
public static class EasingHelper
{
    private const float C1 = 1.70158f;
    private const float C3 = C1 + 1f;

    public static float Evaluate(string easing, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return easing switch
        {
            "ease_in" => t * t,
            "ease_out" => 1f - (1f - t) * (1f - t),
            "ease_in_out" => t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f,
            "ease_in_cubic" => t * t * t,
            "ease_out_cubic" => 1f - MathF.Pow(1f - t, 3f),
            "ease_in_out_cubic" => t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f,
            "ease_in_quart" => t * t * t * t,
            "ease_out_quart" => 1f - MathF.Pow(1f - t, 4f),
            "ease_in_out_quart" => t < 0.5f ? 8f * t * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 4f) / 2f,
            "ease_in_sine" => 1f - MathF.Cos(t * MathF.PI / 2f),
            "ease_out_sine" => MathF.Sin(t * MathF.PI / 2f),
            "ease_in_out_sine" => -(MathF.Cos(MathF.PI * t) - 1f) / 2f,
            "ease_in_expo" => t == 0f ? 0f : MathF.Pow(2f, 10f * t - 10f),
            "ease_out_expo" => t == 1f ? 1f : 1f - MathF.Pow(2f, -10f * t),
            "ease_in_out_expo" => t == 0f ? 0f
                : t == 1f ? 1f
                : t < 0.5f ? MathF.Pow(2f, 20f * t - 10f) / 2f
                : (2f - MathF.Pow(2f, -20f * t + 10f)) / 2f,
            "ease_in_back" => C3 * t * t * t - C1 * t * t,
            "ease_out_back" => 1f + C3 * MathF.Pow(t - 1f, 3f) + C1 * MathF.Pow(t - 1f, 2f),
            "ease_in_out_back" => t < 0.5f
                ? (MathF.Pow(2f * t, 2f) * ((C1 * 1.525f + 1f) * 2f * t - C1 * 1.525f)) / 2f
                : (MathF.Pow(2f * t - 2f, 2f) * ((C1 * 1.525f + 1f) * (2f * t - 2f) + C1 * 1.525f) + 2f) / 2f,
            "ease_out_bounce" => EvaluateOutBounce(t),
            _ => t,
        };
    }

    public static double EvaluateDouble(string easing, double t) => Evaluate(easing, (float)t);

    private static float EvaluateOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;
        if (t < 1f / d1) return n1 * t * t;
        if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
        if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
        t -= 2.625f / d1;
        return n1 * t * t + 0.984375f;
    }
}
