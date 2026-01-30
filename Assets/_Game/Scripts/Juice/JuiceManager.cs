// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Juice/JuiceManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 3.0 (Tam Uyumlu - Tüm metodlar mevcut)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using SparkShot.Core;

namespace SparkShot.Juice
{
    /// <summary>
    /// JUICE MANAGER v3.0
    /// Tüm juice efektlerini yönetir.
    /// Kameraya dokunmaz - EventBus kullanır.
    /// </summary>
    public class JuiceManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        private static JuiceManager _instance;
        public static JuiceManager Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("POST-PROCESSING")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private Volume postProcessVolume;

        [SerializeField] 
        [Range(0f, 1f)] 
        private float chromaticMax = 0.8f;

        [SerializeField] 
        [Range(0f, 0.8f)] 
        private float vignetteMax = 0.6f;

        [Header("══════════════════════════════════════")]
        [Header("SHAKE AYARLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private float launchShake = 0.06f;
        [SerializeField] private float impactShake = 0.1f;
        [SerializeField] private float ricochetShake = 0.08f;
        [SerializeField] private float perfectShake = 0.15f;
        [SerializeField] private float deathShake = 0.4f;

        [Header("══════════════════════════════════════")]
        [Header("HIT-STOP AYARLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private float defaultHitStopDuration = 0.05f;
        [SerializeField] [Range(0f, 0.1f)] private float hitStopTimeScale = 0.02f;

        [Header("══════════════════════════════════════")]
        [Header("ZOOM AYARLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private float zoomPunchAmount = 0.5f;
        [SerializeField] private float zoomPunchDuration = 0.1f;

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE
        // ═══════════════════════════════════════════════════════════════════

        private ChromaticAberration _chromatic;
        private Vignette _vignette;
        private Bloom _bloom;

        private Coroutine _hitStopCoroutine;
        private Coroutine _zoomCoroutine;

        private bool _isInitialized;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            Initialize();
        }

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Initialize()
        {
            if (_isInitialized) return;

            if (postProcessVolume != null && postProcessVolume.profile != null)
            {
                postProcessVolume.profile.TryGet(out _chromatic);
                postProcessVolume.profile.TryGet(out _vignette);
                postProcessVolume.profile.TryGet(out _bloom);
            }

            _isInitialized = true;
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT SİSTEMİ
        // ═══════════════════════════════════════════════════════════════════

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkLaunchedEvent>(HandleLaunch);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(HandleOrbit);
            EventBus.Subscribe<RicochetTriggeredEvent>(HandleRicochet);
            EventBus.Subscribe<PerfectLaunchEvent>(HandlePerfect);
            EventBus.Subscribe<PlayerDiedEvent>(HandleDeath);
            EventBus.Subscribe<VoidApproachingEvent>(HandleVoid);
            EventBus.Subscribe<HitStopEvent>(HandleHitStop);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<SparkLaunchedEvent>(HandleLaunch);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(HandleOrbit);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(HandleRicochet);
            EventBus.Unsubscribe<PerfectLaunchEvent>(HandlePerfect);
            EventBus.Unsubscribe<PlayerDiedEvent>(HandleDeath);
            EventBus.Unsubscribe<VoidApproachingEvent>(HandleVoid);
            EventBus.Unsubscribe<HitStopEvent>(HandleHitStop);
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        // ═══════════════════════════════════════════════════════════════════

        private void HandleLaunch(SparkLaunchedEvent e)
        {
            OnLaunch();
        }

        private void HandleOrbit(SparkOrbitEnteredEvent e)
        {
            OnImpact(1f);
        }

        private void HandleRicochet(RicochetTriggeredEvent e)
        {
            OnRicochet(e);
        }

        private void HandlePerfect(PerfectLaunchEvent e)
        {
            OnPerfectLaunch();
        }

        private void HandleDeath(PlayerDiedEvent e)
        {
            OnDeath();
        }

        private void HandleVoid(VoidApproachingEvent e)
        {
            SetVoidProximity(e.ProximityNormalized);
        }

        private void HandleHitStop(HitStopEvent e)
        {
            DoHitStop(e.Duration);
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC METODLAR (Geriye uyumluluk)
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Fırlatma efekti
        /// </summary>
        public void OnLaunch()
        {
            DoScreenShake(launchShake, 0.1f);
            DoZoomPunch(true);
            DoChromaticPulse(0.08f);
        }

        /// <summary>
        /// Çarpışma efekti
        /// </summary>
        public void OnImpact(float intensity = 1f)
        {
            DoHitStop(0.03f * intensity);
            DoScreenShake(impactShake * intensity, 0.1f);
            DoChromaticPulse(0.1f);
        }

        /// <summary>
        /// Sekme efekti
        /// </summary>
        public void OnRicochet(RicochetTriggeredEvent e)
        {
            float mult = 1f + e.ComboCount * 0.1f;
            mult = Mathf.Min(mult, 1.5f);

            DoHitStop(0.02f * mult);
            DoScreenShake(ricochetShake * mult, 0.1f);
            DoChromaticPulse(0.12f);
        }

        /// <summary>
        /// Ricochet (basit versiyon)
        /// </summary>
        public void OnRicochet(float intensity = 1f)
        {
            DoHitStop(0.02f * intensity);
            DoScreenShake(ricochetShake * intensity, 0.1f);
            DoChromaticPulse(0.08f);
        }

        /// <summary>
        /// Perfect launch efekti
        /// </summary>
        public void OnPerfectLaunch()
        {
            DoHitStop(0.08f);
            DoZoomPunch(true);
            DoScreenShake(perfectShake, 0.15f);
            DoChromaticPulse(0.2f);
        }

        /// <summary>
        /// Ölüm efekti
        /// </summary>
        public void OnDeath()
        {
            DoHitStop(0.2f);
            DoScreenShake(deathShake, 0.3f);
            StartCoroutine(DeathPostProcessRoutine());
        }

        // ═══════════════════════════════════════════════════════════════════
        // SCREEN SHAKE (EventBus üzerinden)
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Ekranı salla (MasterCameraController'a event gönderir)
        /// </summary>
        public void DoScreenShake(float intensity = -1f, float duration = 0.15f)
        {
            if (intensity < 0) intensity = impactShake;
            EventBus.Publish(new ScreenShakeEvent(intensity, duration));
        }

        // ═══════════════════════════════════════════════════════════════════
        // HIT-STOP
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Zamanı durdur
        /// </summary>
        public void DoHitStop(float duration = -1f)
        {
            if (duration < 0) duration = defaultHitStopDuration;

            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
            }
            _hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            float original = Time.timeScale;
            Time.timeScale = hitStopTimeScale;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = original;
            _hitStopCoroutine = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // ZOOM PUNCH
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Zoom punch efekti
        /// </summary>
        public void DoZoomPunch(bool punchIn = true)
        {
            if (Systems.MasterCameraController.HasInstance)
            {
                Systems.MasterCameraController.Instance.SetAimMode(punchIn);
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // POST-PROCESSING
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Chromatic pulse
        /// </summary>
        public void DoChromaticPulse(float duration = 0.15f)
        {
            if (_chromatic != null)
            {
                StartCoroutine(ChromaticRoutine(duration));
            }
        }

        private IEnumerator ChromaticRoutine(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                _chromatic.intensity.value = chromaticMax * (1f - t * t);
                yield return null;
            }
            _chromatic.intensity.value = 0f;
        }

        /// <summary>
        /// Void yakınlık efekti
        /// </summary>
        public void SetVoidProximity(float proximity01)
        {
            proximity01 = Mathf.Clamp01(proximity01);

            if (_vignette != null)
            {
                _vignette.intensity.value = Mathf.Lerp(0.2f, vignetteMax, proximity01);
                _vignette.color.value = Color.Lerp(Color.black, new Color(0.3f, 0f, 0.3f), proximity01);
            }
        }

        private IEnumerator DeathPostProcessRoutine()
        {
            float duration = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;

                if (_chromatic != null)
                    _chromatic.intensity.value = Mathf.Lerp(0f, 1f, t);

                if (_vignette != null)
                    _vignette.intensity.value = Mathf.Lerp(0.2f, 0.8f, t);

                yield return null;
            }
        }

        /// <summary>
        /// Tüm efektleri sıfırla
        /// </summary>
        public void ResetAllEffects()
        {
            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
                _hitStopCoroutine = null;
            }

            Time.timeScale = 1f;

            if (_chromatic != null)
                _chromatic.intensity.value = 0f;

            if (_vignette != null)
            {
                _vignette.intensity.value = 0.2f;
                _vignette.color.value = Color.black;
            }
        }
    }
}