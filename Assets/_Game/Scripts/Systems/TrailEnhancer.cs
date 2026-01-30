// ============================================================================
// SPARKSHOT: HYPERNOVA - OBELISK STUDIOS
// TrailEnhancer.cs - Neon Glow Trail System
// Versiyon: 1.1.0 | Tarih: 24.01.2026
// Yazar: Celâleddin Paşa V7.0
// ============================================================================
// AÇIKLAMA:
// SparkController'daki mevcut Trail'i NEON GLOW haline getirir.
// Combo arttıkça trail kalınlaşır ve renk değiştirir.
// Mevcut EventBus ve JuiceManager ile %100 uyumlu.
// ============================================================================
// KURULUM:
// 1. Bu scripti Spark objesine ekle (veya Trail objesi altına)
// 2. Trail Renderer referansını ata
// 3. Hazır! EventBus üzerinden otomatik çalışır.
// ============================================================================

using UnityEngine;
using SparkShot.Core;
using System.Collections;

namespace SparkShot.Juice
{
    public class TrailEnhancer : MonoBehaviour
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== TRAIL REFERANSI ===")]
        [SerializeField] private TrailRenderer _trail;

        [Header("=== RENK GEÇİŞLERİ (NORMAL) ===")]
        [SerializeField] private Color _startColor = new Color(0f, 1f, 1f, 1f);      // Cyan
        [SerializeField] private Color _midColor = new Color(1f, 0f, 0.67f, 0.8f);   // Magenta
        [SerializeField] private Color _endColor = new Color(1f, 1f, 1f, 0f);        // White fade

        [Header("=== RENK GEÇİŞLERİ (YÜKSEK COMBO) ===")]
        [SerializeField] private Color _highComboStart = new Color(1f, 0.8f, 0f, 1f);  // Altın
        [SerializeField] private Color _highComboMid = new Color(1f, 0.2f, 0f, 0.8f);  // Turuncu
        [SerializeField] private int _highComboThreshold = 10;

        [Header("=== KALINLIK AYARLARI ===")]
        [SerializeField] private float _baseWidth = 0.25f;
        [SerializeField] private float _maxWidth = 0.8f;
        [SerializeField] private float _widthPerCombo = 0.04f;
        [SerializeField] private AnimationCurve _widthCurve = AnimationCurve.EaseInOut(0, 1, 1, 0.1f);

        [Header("=== UZUNLUK AYARLARI ===")]
        [SerializeField] private float _baseTime = 0.25f;
        [SerializeField] private float _maxTime = 0.7f;
        [SerializeField] private float _timePerCombo = 0.025f;

        [Header("=== GLOW ===")]
        [SerializeField] private bool _useAdditiveMaterial = true;
        [SerializeField] [Range(1f, 3f)] private float _glowMultiplier = 1.5f;

        #endregion

        #region === PRIVATE FIELDS ===

        private int _currentCombo = 0;
        private Gradient _normalGradient;
        private Gradient _highComboGradient;
        private Material _trailMaterial;
        private Coroutine _flashCoroutine;

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            if (_trail == null)
                _trail = GetComponent<TrailRenderer>();

            if (_trail == null)
                _trail = GetComponentInChildren<TrailRenderer>();

            SetupGradients();
            SetupMaterial();
            ApplyTrailSettings(0);
        }

        private void OnEnable()
        {
            // EventBus'a abone ol
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            // EventBus aboneliğini iptal et
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        #endregion

        #region === SETUP ===

        private void SetupGradients()
        {
            // Normal gradient (Cyan -> Magenta -> White fade)
            _normalGradient = new Gradient();
            _normalGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(_startColor, 0f),
                    new GradientColorKey(_midColor, 0.5f),
                    new GradientColorKey(_endColor, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.7f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                }
            );

            // High combo gradient (Altın -> Turuncu -> Fade)
            _highComboGradient = new Gradient();
            _highComboGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(_highComboStart, 0f),
                    new GradientColorKey(_highComboMid, 0.5f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
        }

        private void SetupMaterial()
        {
            if (_trail == null) return;

            if (_useAdditiveMaterial)
            {
                // Additive blend için basit sprite shader
                _trailMaterial = new Material(Shader.Find("Sprites/Default"));
                _trail.material = _trailMaterial;
            }
        }

        #endregion

        #region === TRAIL UPDATES ===

        private void ApplyTrailSettings(int combo)
        {
            if (_trail == null) return;

            _currentCombo = combo;

            // Gradient seçimi
            bool isHighCombo = combo >= _highComboThreshold;
            _trail.colorGradient = isHighCombo ? _highComboGradient : _normalGradient;

            // Kalınlık hesaplama
            float targetWidth = Mathf.Min(_baseWidth + (combo * _widthPerCombo), _maxWidth);
            _trail.startWidth = targetWidth;
            _trail.endWidth = targetWidth * 0.05f;
            _trail.widthCurve = _widthCurve;

            // Uzunluk hesaplama
            float targetTime = Mathf.Min(_baseTime + (combo * _timePerCombo), _maxTime);
            _trail.time = targetTime;

            // Glow intensity
            if (_useAdditiveMaterial && _trailMaterial != null)
            {
                float intensity = 1f + (combo * 0.05f);
                intensity = Mathf.Min(intensity, _glowMultiplier);
                Color glowColor = isHighCombo ? _highComboStart : _startColor;
                _trailMaterial.SetColor("_Color", glowColor * intensity);
            }
        }

        /// <summary>
        /// Trail'i anlık parlat (Perfect Launch / Hyper-Dash için)
        /// </summary>
        public void FlashTrail(float duration = 0.12f)
        {
            if (_flashCoroutine != null)
                StopCoroutine(_flashCoroutine);
            
            _flashCoroutine = StartCoroutine(FlashRoutine(duration));
        }

        private IEnumerator FlashRoutine(float duration)
        {
            if (_trail == null) yield break;

            // Orijinal değerleri sakla
            float originalWidth = _trail.startWidth;
            Gradient originalGradient = _trail.colorGradient;

            // Flash: Beyaz ve kalın
            Gradient flashGradient = new Gradient();
            flashGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 0.5f),
                    new GradientColorKey(Color.white, 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.6f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                }
            );

            _trail.colorGradient = flashGradient;
            _trail.startWidth = originalWidth * 2.5f;

            yield return new WaitForSecondsRealtime(duration);

            // Geri dön (smooth)
            float elapsed = 0f;
            float returnDuration = 0.1f;
            
            while (elapsed < returnDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / returnDuration;
                _trail.startWidth = Mathf.Lerp(originalWidth * 2.5f, originalWidth, t);
                yield return null;
            }

            _trail.colorGradient = originalGradient;
            _trail.startWidth = originalWidth;
            _flashCoroutine = null;
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            ApplyTrailSettings(e.ComboCount);

            // Her 5 combo'da flash
            if (e.ComboCount >= 5 && e.ComboCount % 5 == 0)
            {
                FlashTrail(0.08f);
            }
        }

        private void OnSparkLaunched(SparkLaunchedEvent e)
        {
            // Perfect launch (ricochet) ise flash
            if (e.WasRicochet)
            {
                FlashTrail(0.1f);
            }
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            // Yörüngeye girince combo korunuyor
            // Gerekirse burada combo reset logic eklenebilir
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            // Ölümde combo sıfırla ve trail'i normale döndür
            ApplyTrailSettings(0);
        }

        #endregion

        #region === PUBLIC API ===

        /// <summary>
        /// Dışarıdan combo set etmek için
        /// </summary>
        public void SetCombo(int combo)
        {
            ApplyTrailSettings(Mathf.Max(0, combo));
        }

        /// <summary>
        /// Trail'i gizle
        /// </summary>
        public void Hide()
        {
            if (_trail != null)
                _trail.emitting = false;
        }

        /// <summary>
        /// Trail'i göster
        /// </summary>
        public void Show()
        {
            if (_trail != null)
                _trail.emitting = true;
        }

        /// <summary>
        /// Trail'i temizle (teleport için)
        /// </summary>
        public void Clear()
        {
            if (_trail != null)
                _trail.Clear();
        }

        #endregion
    }
}