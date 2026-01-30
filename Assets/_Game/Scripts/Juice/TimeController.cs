// ============================================================================
// SPARKSHOT: HYPERNOVA - TIME CONTROLLER
// Celâleddin Paşa V6.0 - Production Ready
// Smooth Time Effects - Butter Smooth Slow Motion
// ============================================================================

using UnityEngine;
using System.Collections;

namespace SparkShot.Juice
{
    public class TimeController : MonoBehaviour
    {
        // ====================================================================
        // SETTINGS
        // ====================================================================
        
        [Header("=== TIME SETTINGS ===")]
        [SerializeField] private float _defaultTimeScale = 1f;
        [SerializeField] private float _smoothSpeed = 10f;
        
        // ====================================================================
        // PRIVATE FIELDS
        // ====================================================================
        
        private float _targetTimeScale = 1f;
        private float _originalFixedDeltaTime;
        private Coroutine _activeTimePulse;
        private Coroutine _activeSlowMotion;
        
        // ====================================================================
        // PROPERTIES
        // ====================================================================
        
        public float CurrentTimeScale => Time.timeScale;
        public bool IsSlowed => Time.timeScale < 0.99f;
        
        // ====================================================================
        // UNITY LIFECYCLE
        // ====================================================================
        
        private void Awake()
        {
            _originalFixedDeltaTime = Time.fixedDeltaTime;
            _targetTimeScale = _defaultTimeScale;
        }
        
        private void Start()
        {
            Debug.Log("[TimeController] ✅ Initialized - Butter Smooth Time Ready");
        }
        
        private void Update()
        {
            // Smoothly interpolate towards target time scale
            if (Mathf.Abs(Time.timeScale - _targetTimeScale) > 0.001f)
            {
                Time.timeScale = Mathf.Lerp(Time.timeScale, _targetTimeScale, Time.unscaledDeltaTime * _smoothSpeed);
                Time.fixedDeltaTime = _originalFixedDeltaTime * Time.timeScale;
            }
        }
        
        private void OnDestroy()
        {
            // Safety reset
            Time.timeScale = 1f;
            Time.fixedDeltaTime = _originalFixedDeltaTime;
        }
        
        // ====================================================================
        // PUBLIC API
        // ====================================================================
        
        /// <summary>
        /// Brief time pulse - slows then quickly returns
        /// Perfect for impacts
        /// </summary>
        public void TimePulse(float timeScale, float duration)
        {
            if (_activeTimePulse != null)
            {
                StopCoroutine(_activeTimePulse);
            }
            
            _activeTimePulse = StartCoroutine(TimePulseCoroutine(timeScale, duration));
        }
        
        /// <summary>
        /// Extended slow motion with smooth in/out
        /// </summary>
        public void SlowMotion(float timeScale, float duration)
        {
            if (_activeSlowMotion != null)
            {
                StopCoroutine(_activeSlowMotion);
            }
            
            _activeSlowMotion = StartCoroutine(SlowMotionCoroutine(timeScale, duration));
        }
        
        /// <summary>
        /// Instant time freeze (use sparingly)
        /// </summary>
        public void HitStop(float duration)
        {
            StartCoroutine(HitStopCoroutine(duration));
        }
        
        /// <summary>
        /// Set persistent time scale
        /// </summary>
        public void SetTimeScale(float timeScale)
        {
            _targetTimeScale = Mathf.Clamp(timeScale, 0.01f, 2f);
        }
        
        /// <summary>
        /// Reset to normal time
        /// </summary>
        public void ResetTime()
        {
            _targetTimeScale = _defaultTimeScale;
            
            if (_activeTimePulse != null)
            {
                StopCoroutine(_activeTimePulse);
                _activeTimePulse = null;
            }
            
            if (_activeSlowMotion != null)
            {
                StopCoroutine(_activeSlowMotion);
                _activeSlowMotion = null;
            }
        }
        
        // ====================================================================
        // COROUTINES
        // ====================================================================
        
        private IEnumerator TimePulseCoroutine(float timeScale, float duration)
        {
            // Instant slow
            Time.timeScale = timeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime * timeScale;
            
            // Wait (in real time)
            yield return new WaitForSecondsRealtime(duration);
            
            // Smooth return to normal
            _targetTimeScale = _defaultTimeScale;
            _activeTimePulse = null;
        }
        
        private IEnumerator SlowMotionCoroutine(float timeScale, float duration)
        {
            // Smooth slow down
            _targetTimeScale = timeScale;
            
            // Wait
            yield return new WaitForSecondsRealtime(duration);
            
            // Smooth return
            _targetTimeScale = _defaultTimeScale;
            _activeSlowMotion = null;
        }
        
        private IEnumerator HitStopCoroutine(float duration)
        {
            float previousTimeScale = Time.timeScale;
            
            // Freeze
            Time.timeScale = 0.01f;
            Time.fixedDeltaTime = _originalFixedDeltaTime * 0.01f;
            
            // Wait
            yield return new WaitForSecondsRealtime(duration);
            
            // Return to previous or normal
            Time.timeScale = previousTimeScale;
            Time.fixedDeltaTime = _originalFixedDeltaTime * previousTimeScale;
        }
    }
}