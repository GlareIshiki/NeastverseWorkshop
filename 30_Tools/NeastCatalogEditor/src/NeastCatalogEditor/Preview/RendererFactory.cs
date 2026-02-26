using NeastCatalogEditor.Preview.Renderers;

namespace NeastCatalogEditor.Preview;

/// <summary>
/// Factory that creates ControllerRenderer instances by type name.
/// Returns specific visual renderers for implemented types,
/// falls back to StubRenderer for unimplemented ones.
/// </summary>
public static class RendererFactory
{
    public static ControllerRenderer Create(string type) => type switch
    {
        // C-1: Camera + Screen effects
        "CameraFocusCtrl" => new CameraFocusRenderer(),
        "CameraPanCtrl" => new CameraPanRenderer(),
        "CameraReturnCtrl" => new CameraReturnRenderer(),
        "CameraZoomCtrl" => new CameraZoomRenderer(),
        "ScreenShakeCtrl" => new ScreenShakeRenderer(),
        "ScreenFlashCtrl" => new ScreenFlashRenderer(),
        "DimUnitsCtrl" => new DimUnitsRenderer(),
        "RestoreUnitsCtrl" => new RestoreUnitsRenderer(),

        // C-2: Particles + Motion
        "ChargeParticlesCtrl" => new ChargeParticlesRenderer(),
        "ChargeBallCtrl" => new ChargeBallRenderer(),
        "ProjectileCtrl" => new ProjectileRenderer(),
        "BeamCtrl" => new BeamRenderer(),
        "ShockwaveCtrl" => new ShockwaveRenderer(),
        "BossLungeCtrl" => new BossLungeRenderer(),
        "KnockbackCtrl" => new KnockbackRenderer(),
        "DamageShakeCtrl" => new DamageShakeRenderer(),
        "DebrisCtrl" => new DebrisRenderer(),
        "MeteorRainCtrl" => new MeteorRainRenderer(),

        // C-3: Unit + Visual effects
        "UnitGlowCtrl" => new UnitGlowRenderer(),
        "TargetFlashCtrl" => new TargetFlashRenderer(),
        "UnitTremorCtrl" => new UnitTremorRenderer(),
        "AfterImageCtrl" => new AfterImageRenderer(),
        "CutInCtrl" => new CutInRenderer(),
        "SlashEffectCtrl" => new SlashEffectRenderer(),
        "AuraCtrl" => new AuraRenderer(),
        "BloomPulseCtrl" => new BloomPulseRenderer(),
        "HemisphereCtrl" => new HemisphereRenderer(),
        "AoEEffectCtrl" => new AoEEffectRenderer(),
        "WeatherCtrl" => new WeatherRenderer(),
        "StatusVisualCtrl" => new StatusVisualRenderer(),
        "WeaknessPopupCtrl" => new WeaknessPopupRenderer(),

        // C-4: Data / Label / Timing
        "HitDefCtrl" => new HitDefRenderer(),
        "HitApplyCtrl" => new HitApplyRenderer(),
        "HealDefCtrl" => new HealDefRenderer(),
        "DefendDefCtrl" => new DefendDefRenderer(),
        "PartyHealCtrl" => new PartyHealRenderer(),
        "PartyGlowCtrl" => new PartyGlowRenderer(),
        "PlaySndCtrl" => new PlaySndRenderer(),
        "AnimCtrl" => new AnimRenderer(),
        "HitStopCtrl" => new TimingRenderer("HitStopCtrl"),
        "SuperPauseCtrl" => new TimingRenderer("SuperPauseCtrl"),
        "WaitCtrl" => new TimingRenderer("WaitCtrl"),

        _ => new StubRenderer(type),
    };
}
