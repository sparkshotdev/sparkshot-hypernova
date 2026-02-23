// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Data/SparkTuningData.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0 — GDD Bölüm 2.6 Master Tuning Sheet
// AÇIKLAMA: Spark'ın tüm fizik ve gameplay parametrelerini tutan ScriptableObject.
//           SparkData (karakter kimliği) ile ayrı tutulur — separation of concerns.
//           Inspector'dan tune edilir, Runtime'da okunur (immutable).
//           [Range] GDD min/max değerlerini yansıtır.
//
// KULLANIM:
//   Assets/_Game/Data/Tuning/ klasöründe yeni asset oluştur:
//   Create > SparkShot > Spark Tuning Data
//   SparkController'a [SerializeField] private SparkTuningData _tuning ile bağla.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;

namespace SparkShot.Data
{
    [CreateAssetMenu(
        fileName = "SparkTuning_Default",
        menuName  = "SparkShot/Spark Tuning Data",
        order     = 1)]
    public class SparkTuningData : ScriptableObject
    {
        // ── BOYUT / ÇARPIŞMA ────────────────────────────────────────────────

        [Header("═══ BOYUT / ÇARPIŞMA ═══")]
        [Tooltip("Spark'ın fizik hitbox yarıçapı")]
        [Range(0.20f, 0.35f)]
        public float hitboxRadius = 0.25f;

        // ── ORBIT ────────────────────────────────────────────────────────────

        [Header("═══ ORBIT ═══")]
        [Tooltip("Gezegen yüzeyi ile orbit çemberi arası boşluk")]
        [Range(0.05f, 0.25f)]
        public float orbitRadiusOffset = 0.15f;

        [Tooltip("Orbit açısal hızı (derece/saniye)")]
        [Range(90f, 240f)]
        public float orbitAngularSpeed = 180f;

        [Tooltip("Orbit yumuşatma katsayısı (0 = anlık, 0.05 = hafif smooth)")]
        [Range(0f, 0.05f)]
        public float orbitSmoothing = 0.02f;

        // ── AIM (MATRIX SLOW-MO) ────────────────────────────────────────────

        [Header("═══ AIM (Matrix Slow-Mo) ═══")]
        [Tooltip("Gezegenden nişan alırken Time.timeScale değeri")]
        [Range(0.05f, 0.15f)]
        public float aimTimeScale = 0.08f;

        [Tooltip("Havada nişan alırken Time.timeScale değeri")]
        [Range(0.05f, 0.15f)]
        public float midAirAimTimeScale = 0.10f;

        [Tooltip("Sürükleme mesafesi → fırlatma gücü dönüşüm katsayısı")]
        [Range(0.10f, 0.25f)]
        public float dragToPowerScale = 0.15f;

        [Tooltip("Sürükleme ölü bölgesi (titremeyi önler)")]
        [Range(0.02f, 0.08f)]
        public float aimDeadzone = 0.04f;

        [Tooltip("Bu değerin altında güç = aim iptal (yanlış dokunuş koruması)")]
        [Range(0.01f, 0.10f)]
        public float aimCancelThreshold = 0.05f;

        // ── TRAJECTORY ───────────────────────────────────────────────────────

        [Header("═══ TRAJECTORY ═══")]
        [Tooltip("Yörünge çizgisi nokta sayısı (detay)")]
        [Range(20, 40)]
        public int trajectoryPoints = 30;

        [Tooltip("Yörünge çizgisi toplam uzunluğu (birim)")]
        [Range(4f, 10f)]
        public float trajectoryLength = 6f;

        // ── LAUNCH ───────────────────────────────────────────────────────────

        [Header("═══ LAUNCH ═══")]
        [Tooltip("Minimum fırlatma gücü")]
        [Range(8f, 14f)]
        public float minLaunchPower = 10f;

        [Tooltip("Maksimum fırlatma gücü")]
        [Range(20f, 35f)]
        public float maxLaunchPower = 28f;

        [Tooltip("Hız sınırı (cap) — maxLaunchPower'dan biraz fazla olmalı")]
        [Range(25f, 45f)]
        public float launchVelocityCap = 35f;

        // ── RICOCHET ─────────────────────────────────────────────────────────

        [Header("═══ RICOCHET ═══")]
        [Tooltip("Duvardan sekme sonrası hız korunma oranı")]
        [Range(0.75f, 0.92f)]
        public float ricochetRetention = 0.85f;

        [Tooltip("Sekmede minimum hız (bu altına düşmez)")]
        [Range(6f, 10f)]
        public float minRicochetSpeed = 8f;

        // ── MID-AIR TOKEN / HYPER-DASH ───────────────────────────────────────

        [Header("═══ MID-AIR TOKEN / HYPER-DASH ═══")]
        [Tooltip("Bouncer'dan kazanılan charge miktarı (0-1 normalize)")]
        [Range(0.15f, 0.30f)]
        public float chargeGainPerBounce = 0.20f;

        [Tooltip("Wall ricochet başına kazanılan charge")]
        [Range(0.05f, 0.15f)]
        public float chargeGainPerRicochet = 0.10f;

        [Tooltip("HyperDash fırlatma hızı")]
        [Range(25f, 45f)]
        public float hyperDashSpeed = 35f;

        [Tooltip("HyperDash süresi (saniye)")]
        [Range(0.20f, 0.60f)]
        public float hyperDashDuration = 0.35f;

        // ── SQUASH & STRETCH ─────────────────────────────────────────────────

        [Header("═══ SQUASH & STRETCH ═══")]
        [Range(1.0f, 1.8f)] public float squashScaleX   = 1.3f;
        [Range(0.4f, 1.0f)] public float squashScaleY   = 0.7f;
        [Range(0.4f, 1.0f)] public float stretchScaleX  = 0.7f;
        [Range(1.0f, 1.8f)] public float stretchScaleY  = 1.3f;
        [Range(0.04f, 0.15f)] public float squashDuration = 0.08f;
        [Range(0.08f, 0.30f)] public float returnDuration = 0.15f;
        public AnimationCurve squashCurve
            = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        // ── HIT STOP ─────────────────────────────────────────────────────────

        [Header("═══ HIT STOP ═══")]
        [Tooltip("Hit stop süresi (saniye) — çok kısa, sadece his için")]
        [Range(0.02f, 0.08f)]
        public float hitStopDuration = 0.04f;

        [Tooltip("Hit stop sırasında Time.timeScale")]
        [Range(0.01f, 0.15f)]
        public float hitStopTimeScale = 0.05f;

        // ── BASE STATS ────────────────────────────────────────────────────────

        [Header("═══ BASE STATS ═══")]
        public float baseHealth    = 100f;
        public float baseSpeed     = 100f;
        public float baseJumpForce = 100f;

        // ── GÖRSEL ────────────────────────────────────────────────────────────

        [Header("═══ GÖRSEL ═══")]
        public Color normalColor  = new Color(0f,   1f,   1f);      // #00FFFF Cyan
        public Color chargedColor = new Color(1f,   0.8f, 0f);      // Altın
        public Color deadColor    = new Color(0.3f, 0.3f, 0.3f);    // Gri

        // ── FACTORY ───────────────────────────────────────────────────────────

        /// <summary>
        /// Varsayılan değerlerle runtime SparkTuningData oluştur.
        /// Sadece unit test veya fallback amaçlı.
        /// </summary>
        public static SparkTuningData CreateDefault()
            => CreateInstance<SparkTuningData>();

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Tutarlılık kontrolleri
            minLaunchPower    = Mathf.Min(minLaunchPower, maxLaunchPower);
            launchVelocityCap = Mathf.Max(launchVelocityCap, maxLaunchPower);
            hyperDashSpeed    = Mathf.Max(hyperDashSpeed, maxLaunchPower * 0.8f);
        }
#endif
    }
}
