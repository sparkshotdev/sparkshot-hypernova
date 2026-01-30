// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Juice/VFXType.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: VFX efekt türleri enum'u
// ═══════════════════════════════════════════════════════════════════════════

namespace SparkShot.Juice
{
    /// <summary>
    /// Tüm VFX efekt türleri.
    /// ParticleManager bu enum'a göre efekt spawn eder.
    /// </summary>
    public enum VFXType
    {
        // Fırlatma Efektleri
        LaunchBurst = 0,
        PerfectLaunch = 1,

        // Çarpma Efektleri
        ImpactDust = 10,
        Ricochet = 11,
        OrbitEnter = 12,

        // Toplama Efektleri
        StarDustCollect = 20,
        EnergyOrbCollect = 21,
        RareGemCollect = 22,

        // Hyper-Dash Efektleri
        HyperDashCharge = 30,
        HyperDashUse = 31,
        HyperDashTrail = 32,

        // Combo Efektleri
        ComboPopup = 40,
        ComboMilestone = 41,

        // Ölüm Efektleri
        VoidConsume = 50,
        DeathExplosion = 51
    }
}