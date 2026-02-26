using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Helpers;

/// <summary>
/// 42種コントローラのデフォルトJSONパラメータ定義。
/// SpellJsonDeserializer.cs のswitch文と対になる。
/// </summary>
public static class SpellControllerDefaults
{
    private static readonly Dictionary<string, Func<JsonObject>> Defaults = new()
    {
        // ─── Hit / Damage ───
        ["HitDefCtrl"] = () => new JsonObject
        {
            ["type"] = "HitDefCtrl", ["delay"] = 0.0,
            ["multiplier"] = 1.0, ["element"] = "None",
            ["canCrit"] = true, ["canEvade"] = true,
            ["ignoreEvasion"] = false, ["deferApply"] = false,
        },
        ["HitApplyCtrl"] = () => new JsonObject
        {
            ["type"] = "HitApplyCtrl", ["delay"] = 0.0,
        },
        ["KnockbackCtrl"] = () => new JsonObject
        {
            ["type"] = "KnockbackCtrl", ["delay"] = 0.0,
        },
        ["DamageShakeCtrl"] = () => new JsonObject
        {
            ["type"] = "DamageShakeCtrl", ["delay"] = 0.0,
        },
        ["SlashEffectCtrl"] = () => new JsonObject
        {
            ["type"] = "SlashEffectCtrl", ["delay"] = 0.0, ["isCritical"] = false,
        },

        // ─── Heal / Defend ───
        ["HealDefCtrl"] = () => new JsonObject
        {
            ["type"] = "HealDefCtrl", ["delay"] = 0.0, ["percent"] = 0.25,
        },
        ["DefendDefCtrl"] = () => new JsonObject
        {
            ["type"] = "DefendDefCtrl", ["delay"] = 0.0,
            ["reduction"] = 0.5, ["dodgeChance"] = 0.0, ["reflectRate"] = 0.0, ["counter"] = false,
        },
        ["PartyHealCtrl"] = () => new JsonObject
        {
            ["type"] = "PartyHealCtrl", ["delay"] = 0.0,
            ["hpPercent"] = 0.25, ["mpPercent"] = 0.0,
        },

        // ─── Camera ───
        ["CameraFocusCtrl"] = () => new JsonObject
        {
            ["type"] = "CameraFocusCtrl", ["delay"] = 0.0,
            ["focusTarget"] = "attacker", ["zoomSize"] = 5.0, ["duration"] = 0.4, ["easing"] = "ease_in_out_cubic",
        },
        ["CameraPanCtrl"] = () => new JsonObject
        {
            ["type"] = "CameraPanCtrl", ["delay"] = 0.0,
            ["waypoints"] = new JsonArray("attacker", "target"),
            ["duration"] = 0.6, ["easing"] = "ease_in_out_cubic", ["zoomSize"] = 0.0, ["restoreOnComplete"] = true,
        },
        ["CameraReturnCtrl"] = () => new JsonObject
        {
            ["type"] = "CameraReturnCtrl", ["delay"] = 0.0,
            ["duration"] = 0.3, ["easing"] = "ease_out_cubic",
        },
        ["CameraZoomCtrl"] = () => new JsonObject
        {
            ["type"] = "CameraZoomCtrl", ["delay"] = 0.0,
            ["targetSize"] = 3.5, ["zoomInTime"] = 0.3, ["holdTime"] = 0.5, ["zoomOutTime"] = 0.3,
        },
        ["CutInCtrl"] = () => new JsonObject
        {
            ["type"] = "CutInCtrl", ["delay"] = 0.0, ["angle"] = 0.0,
        },

        // ─── Particles / Effects ───
        ["ChargeParticlesCtrl"] = () => new JsonObject
        {
            ["type"] = "ChargeParticlesCtrl", ["delay"] = 0.0,
            ["count"] = 12, ["radius"] = 3.0, ["duration"] = 0.8, ["spiral"] = true,
            ["color"] = MakeColor(0.5, 0.8, 1.0),
        },
        ["ChargeBallCtrl"] = () => new JsonObject
        {
            ["type"] = "ChargeBallCtrl", ["delay"] = 0.0,
            ["duration"] = 0.8, ["maxScale"] = 2.0, ["rotate"] = false,
            ["startColor"] = MakeColor(0.5, 0.8, 1.0),
            ["endColor"] = MakeColor(1.0, 1.0, 1.0),
        },
        ["ShockwaveCtrl"] = () => new JsonObject
        {
            ["type"] = "ShockwaveCtrl", ["delay"] = 0.0,
            ["color"] = MakeColor(1.0, 1.0, 1.0),
            ["maxRadius"] = 5.0, ["duration"] = 0.5,
        },
        ["DebrisCtrl"] = () => new JsonObject
        {
            ["type"] = "DebrisCtrl", ["delay"] = 0.0,
            ["count"] = 8, ["speed"] = 5.0, ["duration"] = 0.6,
            ["color"] = MakeColor(0.8, 0.6, 0.3), ["reverse"] = false,
        },
        ["HemisphereCtrl"] = () => new JsonObject
        {
            ["type"] = "HemisphereCtrl", ["delay"] = 0.0,
            ["expandDuration"] = 0.3, ["collapseDuration"] = 0.2, ["maxScale"] = 5.0,
            ["color"] = MakeColor(1.0, 0.8, 0.2),
        },
        ["MeteorRainCtrl"] = () => new JsonObject
        {
            ["type"] = "MeteorRainCtrl", ["delay"] = 0.0,
            ["count"] = 5, ["interval"] = 0.15,
            ["color"] = MakeColor(1.0, 0.4, 0.1),
        },
        ["BloomPulseCtrl"] = () => new JsonObject
        {
            ["type"] = "BloomPulseCtrl", ["delay"] = 0.0,
            ["intensity"] = 1.5, ["duration"] = 0.2,
        },

        // ─── Screen Effects ───
        ["ScreenShakeCtrl"] = () => new JsonObject
        {
            ["type"] = "ScreenShakeCtrl", ["delay"] = 0.0,
            ["intensity"] = 5.0, ["duration"] = 0.3,
        },
        ["ScreenFlashCtrl"] = () => new JsonObject
        {
            ["type"] = "ScreenFlashCtrl", ["delay"] = 0.0,
            ["color"] = MakeColor(1.0, 1.0, 1.0), ["duration"] = 0.2,
        },
        ["DimUnitsCtrl"] = () => new JsonObject
        {
            ["type"] = "DimUnitsCtrl", ["delay"] = 0.0, ["brightness"] = 0.3,
        },
        ["RestoreUnitsCtrl"] = () => new JsonObject
        {
            ["type"] = "RestoreUnitsCtrl", ["delay"] = 0.0, ["duration"] = 0.3,
        },

        // ─── Unit Visual ───
        ["UnitGlowCtrl"] = () => new JsonObject
        {
            ["type"] = "UnitGlowCtrl", ["delay"] = 0.0,
            ["target"] = "Attacker", ["color"] = MakeColor(1.0, 1.0, 1.0),
        },
        ["UnitTremorCtrl"] = () => new JsonObject
        {
            ["type"] = "UnitTremorCtrl", ["delay"] = 0.0,
            ["duration"] = 0.5, ["startMag"] = 0.02, ["endMag"] = 0.08,
        },
        ["TargetFlashCtrl"] = () => new JsonObject
        {
            ["type"] = "TargetFlashCtrl", ["delay"] = 0.0,
            ["color"] = MakeColor(1.0, 1.0, 1.0), ["duration"] = 0.5,
        },
        ["PartyGlowCtrl"] = () => new JsonObject
        {
            ["type"] = "PartyGlowCtrl", ["delay"] = 0.0,
            ["color"] = MakeColor(0.5, 1.0, 0.5),
        },
        ["AfterImageCtrl"] = () => new JsonObject
        {
            ["type"] = "AfterImageCtrl", ["delay"] = 0.0,
            ["length"] = 5, ["color"] = MakeColor(0.5, 0.5, 1.0),
        },

        // ─── Motion ───
        ["ProjectileCtrl"] = () => new JsonObject
        {
            ["type"] = "ProjectileCtrl", ["delay"] = 0.0,
            ["path"] = "Parabolic", ["duration"] = 0.5,
            ["startScale"] = 0.5, ["endScale"] = 1.0,
            ["startColor"] = MakeColor(1.0, 1.0, 1.0),
            ["endColor"] = MakeColor(1.0, 0.8, 0.2),
        },
        ["BeamCtrl"] = () => new JsonObject
        {
            ["type"] = "BeamCtrl", ["delay"] = 0.0,
            ["extendDuration"] = 0.2, ["sustainDuration"] = 0.5,
            ["coreColor"] = MakeColor(1.0, 1.0, 1.0),
            ["glowColor"] = MakeColor(0.6, 0.8, 1.0, 0.5),
            ["outerColor"] = MakeColor(0.4, 0.6, 1.0, 0.25),
        },
        ["BossLungeCtrl"] = () => new JsonObject
        {
            ["type"] = "BossLungeCtrl", ["delay"] = 0.0,
            ["distanceRatio"] = 0.15, ["lungeDuration"] = 0.1, ["returnDuration"] = 0.15,
        },

        // ─── Timing ───
        ["HitStopCtrl"] = () => new JsonObject
        {
            ["type"] = "HitStopCtrl", ["delay"] = 0.0, ["duration"] = 0.05,
        },
        ["SuperPauseCtrl"] = () => new JsonObject
        {
            ["type"] = "SuperPauseCtrl", ["delay"] = 0.0, ["duration"] = 0.5,
        },
        ["WaitCtrl"] = () => new JsonObject
        {
            ["type"] = "WaitCtrl", ["delay"] = 0.0, ["duration"] = 0.3,
        },

        // ─── Animation / Audio ───
        ["AnimCtrl"] = () => new JsonObject
        {
            ["type"] = "AnimCtrl", ["delay"] = 0.0, ["animationType"] = "Attack",
        },
        ["PlaySndCtrl"] = () => new JsonObject
        {
            ["type"] = "PlaySndCtrl", ["delay"] = 0.0, ["category"] = "hit", ["volume"] = 1.0,
        },

        // ─── Status / Weather / Aura ───
        ["AuraCtrl"] = () => new JsonObject
        {
            ["type"] = "AuraCtrl", ["delay"] = 0.0,
            ["auraType"] = "PowerUp", ["targetIsAttacker"] = true,
        },
        ["AoEEffectCtrl"] = () => new JsonObject
        {
            ["type"] = "AoEEffectCtrl", ["delay"] = 0.0,
            ["element"] = "Fire", ["duration"] = 1.0, ["waveInterval"] = 0.1, ["count"] = 20,
        },
        ["WeatherCtrl"] = () => new JsonObject
        {
            ["type"] = "WeatherCtrl", ["delay"] = 0.0,
            ["weatherType"] = "Rain", ["duration"] = 2.0, ["intensity"] = 0.7,
        },
        ["WeaknessPopupCtrl"] = () => new JsonObject
        {
            ["type"] = "WeaknessPopupCtrl", ["delay"] = 0.0,
            ["atkElement"] = "Fire", ["defElement"] = "Ice", ["duration"] = 0.8,
        },
        ["StatusVisualCtrl"] = () => new JsonObject
        {
            ["type"] = "StatusVisualCtrl", ["delay"] = 0.0,
            ["effectType"] = "AtkUp", ["duration"] = 1.0, ["targetIsAttacker"] = false,
        },
    };

    /// <summary>全コントローラ名を取得（カテゴリ順）</summary>
    public static IReadOnlyList<string> AllTypes { get; } = Defaults.Keys.ToList();

    /// <summary>指定タイプのデフォルトパラメータJSONを生成</summary>
    public static JsonObject CreateDefault(string type)
    {
        if (Defaults.TryGetValue(type, out var factory))
            return factory();
        return new JsonObject { ["type"] = type, ["delay"] = 0.0 };
    }

    private static JsonObject MakeColor(double r, double g, double b, double a = 1.0)
        => new() { ["r"] = r, ["g"] = g, ["b"] = b, ["a"] = a };
}
