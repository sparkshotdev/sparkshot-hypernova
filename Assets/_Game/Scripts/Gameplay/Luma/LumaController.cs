// ============================================================================
// SPARKSHOT: HYPERNOVA - LUMA CONTROLLER
// Celâleddin Paşa V6.0 - Production Ready
// Spark's Companion - Orbits, Follows, Reacts
// ============================================================================

using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Gameplay
{
    public class LumaController : MonoBehaviour
    {
        // ====================================================================
        // INSPECTOR SETTINGS
        // ====================================================================
        
        [Header("=== ORBIT SETTINGS ===")]
        [Tooltip("Distance from Spark when orbiting")]
        [SerializeField] private float _orbitRadius = 0.8f;
        
        [Tooltip("Orbit rotation speed in degrees per second")]
        [SerializeField] private float _orbitSpeed = 180f;
        
        [Header("=== FOLLOW SETTINGS ===")]
        [Tooltip("Distance behind Spark when following")]
        [SerializeField] private float _followDistance = 1.2f;
        
        [Tooltip("Follow smoothness")]
        [SerializeField] private float _followSmoothTime = 0.15f;
        
        [Header("=== FLOAT EFFECT ===")]
        [Tooltip("Vertical float amplitude")]
        [SerializeField] private float _floatAmplitude = 0.1f;
        
        [Tooltip("Float animation speed")]
        [SerializeField] private float _floatSpeed = 2f;
        
        [Header("=== AIM MODE ===")]
        [Tooltip("Speed when moving to aim target")]
        [SerializeField] private float _aimMoveSpeed = 12f;
        
        [Header("=== COLORS ===")]
        [SerializeField] private Color _calmColor = new Color(0.3f, 0.8f, 1f, 1f);
        [SerializeField] private Color _excitedColor = new Color(1f, 0.9f, 0.3f, 1f);
        [SerializeField] private Color _aimColor = new Color(1f, 1f, 0.5f, 1f);
        [SerializeField] private float _colorTransitionSpeed = 5f;
        
        [Header("=== SCALE PULSE ===")]
        [SerializeField] private float _pulseSpeed = 3f;
        [SerializeField] private float _pulseAmount = 0.1f;
        
        [Header("=== REFERENCES ===")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private TrailRenderer _trail;
        
        // ====================================================================
        // PRIVATE FIELDS
        // ====================================================================
        
        private Transform _spark;
        private SparkController _sparkController;
        
        // Orbit state
        private float _orbitAngle = 0f;
        
        // Follow state
        private Vector3 _followVelocity;
        
        // Aim state
        private bool _isAimMode = false;
        private Vector3 _aimTargetPosition;
        
        // Visual state
        private Color _targetColor;
        private Vector3 _baseScale;
        
        // ====================================================================
        // PROPERTIES
        // ====================================================================
        
        public bool IsAimMode => _isAimMode;
        
        // ====================================================================
        // UNITY LIFECYCLE
        // ====================================================================
        
        private void Start()
        {
            Initialize();
            SubscribeToEvents();
            
            Debug.Log("[Luma] ✅ Luma initialized!");
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        
        private void Update()
        {
            if (_spark == null)
            {
                FindSpark();
                return;
            }
            
            UpdateMovement();
            UpdateVisuals();
        }
        
        // ====================================================================
        // INITIALIZATION
        // ====================================================================
        
        private void Initialize()
        {
            // Cache components
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            
            // Store base scale
            _baseScale = transform.localScale;
            
            // Set initial color
            _targetColor = _calmColor;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _calmColor;
            }
            
            // Find Spark
            FindSpark();
        }
        
        private void FindSpark()
        {
            _sparkController = FindFirstObjectByType<SparkController>();
            if (_sparkController != null)
            {
                _spark = _sparkController.transform;
            }
        }
        
        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnSparkOrbitEntered);
            EventBus.Subscribe<SparkOrbitExitedEvent>(OnSparkOrbitExited);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
        }
        
        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnSparkOrbitEntered);
            EventBus.Unsubscribe<SparkOrbitExitedEvent>(OnSparkOrbitExited);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
        }
        
        // ====================================================================
        // MOVEMENT
        // ====================================================================
        
        private void UpdateMovement()
        {
            if (_sparkController == null) return;
            
            // Aim mode takes priority
            if (_isAimMode && _aimTargetPosition != Vector3.zero)
            {
                MoveToAimTarget();
                return;
            }
            
            // Choose movement based on Spark state
            SparkState sparkState = _sparkController.CurrentState;
            
            switch (sparkState)
            {
                case SparkState.Orbiting:
                case SparkState.Aiming:
                    OrbitAroundSpark();
                    break;
                    
                case SparkState.Flying:
                    FollowBehindSpark();
                    break;
                    
                default:
                    FloatNearSpark();
                    break;
            }
        }
        
        /// <summary>
        /// Orbit around Spark when Spark is on a planet
        /// </summary>
        private void OrbitAroundSpark()
        {
            // Update orbit angle
            _orbitAngle += _orbitSpeed * Time.deltaTime;
            if (_orbitAngle >= 360f) _orbitAngle -= 360f;
            
            // Calculate orbit position
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 orbitOffset = new Vector3(
                Mathf.Cos(rad) * _orbitRadius,
                Mathf.Sin(rad) * _orbitRadius,
                0f
            );
            
            // Add float effect
            float floatOffset = Mathf.Sin(Time.time * _floatSpeed) * _floatAmplitude;
            orbitOffset.y += floatOffset;
            
            // Apply position
            Vector3 targetPos = _spark.position + orbitOffset;
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 10f);
        }
        
        /// <summary>
        /// Follow behind Spark when flying
        /// </summary>
        private void FollowBehindSpark()
        {
            Vector2 sparkVelocity = _sparkController.Velocity;
            Vector3 targetPos;
            
            if (sparkVelocity.magnitude > 1f)
            {
                // Stay behind Spark based on velocity direction
                Vector3 behindOffset = -(Vector3)(sparkVelocity.normalized * _followDistance);
                targetPos = _spark.position + behindOffset;
            }
            else
            {
                // Default position when slow
                targetPos = _spark.position + new Vector3(-_followDistance, 0.2f, 0f);
            }
            
            // Add float effect
            targetPos.y += Mathf.Sin(Time.time * _floatSpeed) * _floatAmplitude;
            
            // Smooth follow
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPos,
                ref _followVelocity,
                _followSmoothTime
            );
        }
        
        /// <summary>
        /// Float near Spark when idle
        /// </summary>
        private void FloatNearSpark()
        {
            Vector3 targetPos = _spark.position + new Vector3(
                Mathf.Sin(Time.time * 0.5f) * 0.2f - 0.6f,
                Mathf.Sin(Time.time * _floatSpeed) * _floatAmplitude + 0.4f,
                0f
            );
            
            transform.position = Vector3.SmoothDamp(
                transform.position,
                targetPos,
                ref _followVelocity,
                _followSmoothTime
            );
        }
        
        /// <summary>
        /// Move to aim target position (for LumaLightBeam)
        /// </summary>
        private void MoveToAimTarget()
        {
            transform.position = Vector3.Lerp(
                transform.position,
                _aimTargetPosition,
                Time.deltaTime * _aimMoveSpeed
            );
            
            _targetColor = _aimColor;
        }
        
        // ====================================================================
        // VISUALS
        // ====================================================================
        
        private void UpdateVisuals()
        {
            UpdateColor();
            UpdateScale();
            UpdateTrail();
        }
        
        private void UpdateColor()
        {
            if (_spriteRenderer == null) return;
            
            _spriteRenderer.color = Color.Lerp(
                _spriteRenderer.color,
                _targetColor,
                Time.deltaTime * _colorTransitionSpeed
            );
        }
        
        private void UpdateScale()
        {
            float pulse = 1f + Mathf.Sin(Time.time * _pulseSpeed) * _pulseAmount;
            transform.localScale = _baseScale * pulse;
        }
        
        private void UpdateTrail()
        {
            if (_trail == null || _spriteRenderer == null) return;
            
            _trail.startColor = _spriteRenderer.color;
            
            Color endColor = _spriteRenderer.color;
            endColor.a = 0f;
            _trail.endColor = endColor;
        }
        
        // ====================================================================
        // PUBLIC API (For LumaLightBeam)
        // ====================================================================
        
        /// <summary>
        /// Enable/disable aim mode
        /// </summary>
        public void SetAimMode(bool isAiming)
        {
            _isAimMode = isAiming;
            
            if (!isAiming)
            {
                _aimTargetPosition = Vector3.zero;
                _targetColor = _calmColor;
            }
            else
            {
                _targetColor = _aimColor;
            }
        }
        
        /// <summary>
        /// Set the target position for aim mode
        /// </summary>
        public void SetTargetPosition(Vector3 position)
        {
            _aimTargetPosition = position;
        }
        
        /// <summary>
        /// Set Luma's mood/color
        /// </summary>
        public void SetMood(string mood)
        {
            switch (mood.ToLower())
            {
                case "calm":
                    _targetColor = _calmColor;
                    break;
                case "excited":
                    _targetColor = _excitedColor;
                    break;
                case "aim":
                    _targetColor = _aimColor;
                    break;
            }
        }
        
        // ====================================================================
        // EVENT HANDLERS
        // ====================================================================
        
        private void OnSparkOrbitEntered(SparkOrbitEnteredEvent e)
        {
            _targetColor = _calmColor;
            _isAimMode = false;
            _aimTargetPosition = Vector3.zero;
        }
        
        private void OnSparkOrbitExited(SparkOrbitExitedEvent e)
        {
            _targetColor = _excitedColor;
            _isAimMode = false;
            _aimTargetPosition = Vector3.zero;
        }
        
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            // Get excited on ricochet
            _targetColor = Color.Lerp(_excitedColor, Color.white, e.ComboCount * 0.1f);
            
            // Quick scale punch
            StartCoroutine(ScalePunchCoroutine());
        }
        
        private System.Collections.IEnumerator ScalePunchCoroutine()
        {
            float duration = 0.15f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
                transform.localScale = _baseScale * scale;
                yield return null;
            }
            
            transform.localScale = _baseScale;
        }
    }
}