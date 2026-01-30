// ═══════════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — VOID DANGER INDICATOR
// MEVCUT EVENTBUS İLE UYUMLU VERSİYON
// ═══════════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using SparkShot.Core; // MEVCUT EVENTBUS NAMESPACE'İ

namespace SparkShot.Gameplay.Void
{
    /// <summary>
    /// Void yakınlık göstergesi.
    /// Ekran kenarında kırmızı vignette + nabız efekti.
    /// </summary>
    public class VoidDangerIndicator : MonoBehaviour
    {
        #region ═══════════════════════════════════════════════════════════════
        // SERIALIZED FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        [Header("═══════════════════════════════════════════")]
        [Header("REFERENCES")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        [Tooltip("Vignette Image (ekranı kaplayan radial gradient)")]
        private Image vignetteImage;
        
        [SerializeField]
        [Tooltip("The Void referansı")]
        private TheVoid theVoid;
        
        [SerializeField]
        [Tooltip("Oyuncu Transform'u")]
        private Transform playerTransform;
        
        [Header("═══════════════════════════════════════════")]
        [Header("VIGNETTE SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private float maxDistance = 15f;
        
        [SerializeField]
        private float minDistance = 3f;
        
        [SerializeField]
        [Range(0f, 1f)]
        private float maxAlpha = 0.6f;
        
        [SerializeField]
        private float pulseSpeed = 3f;
        
        [SerializeField]
        [Range(0f, 0.3f)]
        private float pulseIntensity = 0.15f;
        
        [SerializeField]
        private Color vignetteColor = new Color(1f, 0f, 0f, 1f);
        
        [Header("═══════════════════════════════════════════")]
        [Header("UI BAR (Opsiyonel)")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private Image dangerBar;
        
        [SerializeField]
        private Gradient dangerBarGradient;
        
        #region ═══════════════════════════════════════════════════════════════
        // PRIVATE FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        private float _currentDanger;
        private float _targetDanger;
        private bool _isActive;
        private const float DANGER_LERP_SPEED = 5f;
        
        #region ═══════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        #endregion ════════════════════════════════════════════════════════════
        
        private void Awake()
        {
            ValidateReferences();
            InitializeVisuals();
        }
        
        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }
        
        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }
        
        private void Update()
        {
            if (!_isActive) return;
            
            UpdateDangerLevel();
            UpdateVisuals();
            PublishProximityEvent();
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // INITIALIZATION
        #endregion ════════════════════════════════════════════════════════════
        
        private void ValidateReferences()
        {
            if (vignetteImage == null)
            {
                Debug.LogWarning("[VoidDangerIndicator] Vignette Image atanmamış!");
            }
            
            if (theVoid == null)
            {
                theVoid = FindFirstObjectByType<TheVoid>();
            }
            
            if (playerTransform == null)
            {
                SparkController spark = FindFirstObjectByType<SparkController>();
                if (spark != null)
                {
                    playerTransform = spark.transform;
                }
            }
        }
        
        private void InitializeVisuals()
        {
            if (vignetteImage != null)
            {
                Color c = vignetteColor;
                c.a = 0f;
                vignetteImage.color = c;
            }
            
            if (dangerBar != null)
            {
                dangerBar.fillAmount = 0f;
            }
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        #endregion ════════════════════════════════════════════════════════════
        
        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            _isActive = e.NewState == GameState.Playing;
            
            if (!_isActive)
            {
                _targetDanger = 0f;
                _currentDanger = 0f;
                UpdateVisualsImmediate();
            }
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // UPDATE LOGIC
        #endregion ════════════════════════════════════════════════════════════
        
        private void UpdateDangerLevel()
        {
            if (theVoid == null || playerTransform == null) return;
            
            float distance = playerTransform.position.y - theVoid.transform.position.y;
            
            _targetDanger = 1f - Mathf.InverseLerp(minDistance, maxDistance, distance);
            _targetDanger = Mathf.Clamp01(_targetDanger);
            
            _currentDanger = Mathf.Lerp(_currentDanger, _targetDanger, Time.deltaTime * DANGER_LERP_SPEED);
        }
        
        private void UpdateVisuals()
        {
            UpdateVignette();
            UpdateDangerBar();
        }
        
        private void UpdateVisualsImmediate()
        {
            _currentDanger = _targetDanger;
            UpdateVignette();
            UpdateDangerBar();
        }
        
        private void UpdateVignette()
        {
            if (vignetteImage == null) return;
            
            float baseAlpha = _currentDanger * maxAlpha;
            
            float pulse = 0f;
            if (_currentDanger > 0.5f)
            {
                float normalizedDanger = (_currentDanger - 0.5f) / 0.5f;
                float pulseFrequency = pulseSpeed * (1f + normalizedDanger);
                pulse = Mathf.Sin(Time.time * pulseFrequency) * pulseIntensity * normalizedDanger;
            }
            
            Color c = vignetteColor;
            c.a = Mathf.Clamp01(baseAlpha + pulse);
            vignetteImage.color = c;
        }
        
        private void UpdateDangerBar()
        {
            if (dangerBar == null) return;
            
            dangerBar.fillAmount = _currentDanger;
            
            if (dangerBarGradient != null)
            {
                dangerBar.color = dangerBarGradient.Evaluate(_currentDanger);
            }
        }
        
        private void PublishProximityEvent()
        {
            // VoidApproachingEvent kullan (mevcut EventBus'ta var)
            EventBus.Publish(new VoidApproachingEvent(_currentDanger));
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // PUBLIC API
        #endregion ════════════════════════════════════════════════════════════
        
        public float CurrentDanger => _currentDanger;
        public bool IsInDangerZone => _currentDanger >= 0.7f;
        public bool IsCritical => _currentDanger >= 0.9f;
        
        public void SetReferences(TheVoid voidRef, Transform player)
        {
            theVoid = voidRef;
            playerTransform = player;
        }
    }
}