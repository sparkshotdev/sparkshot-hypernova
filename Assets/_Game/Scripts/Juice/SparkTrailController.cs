// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Juice/SparkTrailController.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Spark'ın neon trail efekti yönetimi
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;

namespace SparkShot.Juice
{
    /// <summary>
    /// Spark'ın arkasındaki neon izi kontrol eder.
    /// Hıza göre renk ve kalınlık değişir.
    /// </summary>
    [RequireComponent(typeof(TrailRenderer))]
    public class SparkTrailController : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR AYARLARI
        // ═══════════════════════════════════════════════════════════════════

        [Header("=== REFERANSLAR ===")]
        [SerializeField] private Rigidbody2D sparkRigidbody;

        [Header("=== HIZ EŞİKLERİ ===")]
        [SerializeField] private float normalSpeed = 10f;
        [SerializeField] private float fastSpeed = 25f;

        [Header("=== KALINLIK ===")]
        [SerializeField] private float minWidth = 0.1f;
        [SerializeField] private float maxWidth = 0.5f;

        [Header("=== UZUNLUK ===")]
        [SerializeField] private float minTime = 0.1f;
        [SerializeField] private float maxTime = 0.4f;

        [Header("=== RENKLER ===")]
        [SerializeField] private Color normalColorStart = new Color(0f, 0.94f, 1f, 1f);
        [SerializeField] private Color normalColorEnd = new Color(0f, 0.5f, 1f, 0f);
        [SerializeField] private Color fastColorStart = new Color(1f, 0f, 0.67f, 1f);
        [SerializeField] private Color fastColorEnd = new Color(1f, 0.5f, 0f, 0f);
        [SerializeField] private Color hyperDashColorStart = Color.white;
        [SerializeField] private Color hyperDashColorEnd = new Color(0f, 0.94f, 1f, 0f);

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE DEĞİŞKENLER
        // ═══════════════════════════════════════════════════════════════════

        private TrailRenderer _trail;
        private bool _isHyperDashing = false;

        private Gradient _normalGradient;
        private Gradient _fastGradient;
        private Gradient _hyperDashGradient;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            _trail = GetComponent<TrailRenderer>();

            if (sparkRigidbody == null)
            {
                sparkRigidbody = GetComponentInParent<Rigidbody2D>();
            }

            SetupGradients();
        }

        private void Update()
        {
            if (sparkRigidbody == null || _trail == null) return;

            float speed = sparkRigidbody.linearVelocity.magnitude;
            UpdateTrail(speed);
        }

        // ═══════════════════════════════════════════════════════════════════
        // GRADIENT KURULUMU
        // ═══════════════════════════════════════════════════════════════════

        private void SetupGradients()
        {
            // Normal Gradient
            _normalGradient = new Gradient();
            _normalGradient.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(normalColorStart, 0f),
                    new GradientColorKey(normalColorEnd, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );

            // Fast Gradient
            _fastGradient = new Gradient();
            _fastGradient.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(fastColorStart, 0f),
                    new GradientColorKey(fastColorEnd, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );

            // Hyper-Dash Gradient
            _hyperDashGradient = new Gradient();
            _hyperDashGradient.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(hyperDashColorStart, 0f),
                    new GradientColorKey(hyperDashColorEnd, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
        }

        // ═══════════════════════════════════════════════════════════════════
        // TRAIL GÜNCELLEMESİ
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateTrail(float speed)
        {
            // Normalize (0-1 arası)
            float t = Mathf.InverseLerp(normalSpeed, fastSpeed, speed);
            t = Mathf.Clamp01(t);

            // Kalınlık
            float width = Mathf.Lerp(minWidth, maxWidth, t);
            _trail.startWidth = width;
            _trail.endWidth = width * 0.1f;

            // Uzunluk
            _trail.time = Mathf.Lerp(minTime, maxTime, t);

            // Renk
            if (_isHyperDashing)
            {
                _trail.colorGradient = _hyperDashGradient;
            }
            else
            {
                _trail.colorGradient = LerpGradient(_normalGradient, _fastGradient, t);
            }
        }

        private Gradient LerpGradient(Gradient a, Gradient b, float t)
        {
            Color startA = a.Evaluate(0f);
            Color startB = b.Evaluate(0f);
            Color endA = a.Evaluate(1f);
            Color endB = b.Evaluate(1f);

            Gradient result = new Gradient();
            result.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(Color.Lerp(startA, startB, t), 0f),
                    new GradientColorKey(Color.Lerp(endA, endB, t), 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(Mathf.Lerp(startA.a, startB.a, t), 0f),
                    new GradientAlphaKey(Mathf.Lerp(endA.a, endB.a, t), 1f)
                }
            );

            return result;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Hyper-Dash modunu aç/kapat
        /// </summary>
        public void SetHyperDashMode(bool active)
        {
            _isHyperDashing = active;
        }

        /// <summary>
        /// Trail'i temizle
        /// </summary>
        public void ClearTrail()
        {
            if (_trail != null)
            {
                _trail.Clear();
            }
        }

        /// <summary>
        /// Trail'i patla ve temizle
        /// </summary>
        public void ExplodeTrail()
        {
            StartCoroutine(ExplodeRoutine());
        }

        private System.Collections.IEnumerator ExplodeRoutine()
        {
            _trail.emitting = false;

            float duration = 0.3f;
            float elapsed = 0f;
            float originalWidth = _trail.startWidth;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;

                _trail.startWidth = Mathf.Lerp(originalWidth, originalWidth * 3f, t);
                _trail.endWidth = _trail.startWidth;

                yield return null;
            }

            _trail.Clear();
            _trail.startWidth = originalWidth;
            _trail.endWidth = originalWidth * 0.1f;
            _trail.emitting = true;
        }
    }
}