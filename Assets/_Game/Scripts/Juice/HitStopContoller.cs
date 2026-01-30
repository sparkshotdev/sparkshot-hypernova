// ═══════════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — HIT-STOP CONTROLLER
// MEVCUT EVENTBUS İLE UYUMLU VERSİYON
// ═══════════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections;
using SparkShot.Core; // MEVCUT EVENTBUS NAMESPACE'İ

namespace SparkShot.Juice
{
    /// <summary>
    /// Hit-stop (frame freeze) sistemi.
    /// Zamanı kısaca durdurarak vuruş ağırlığı hissi verir.
    /// </summary>
    public class HitStopController : MonoBehaviour
    {
        #region ═══════════════════════════════════════════════════════════════
        // SINGLETON
        #endregion ════════════════════════════════════════════════════════════
        
        private static HitStopController _instance;
        public static HitStopController Instance => _instance;
        
        #region ═══════════════════════════════════════════════════════════════
        // SERIALIZED FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        [Header("═══════════════════════════════════════════")]
        [Header("HIT-STOP SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        [Range(0.01f, 0.2f)]
        private float orbitCatchDuration = 0.035f;
        
        [SerializeField]
        [Range(0.01f, 0.2f)]
        private float ricochetDuration = 0.05f;
        
        [SerializeField]
        [Range(0.01f, 0.2f)]
        private float perfectDuration = 0.06f;
        
        [SerializeField]
        [Range(0.05f, 0.5f)]
        private float deathDuration = 0.15f;
        
        [SerializeField]
        private bool hitStopEnabled = true;
        
        #region ═══════════════════════════════════════════════════════════════
        // PRIVATE FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        private bool _isFrozen;
        private Coroutine _freezeCoroutine;
        private float _originalFixedDeltaTime;
        private float _lastFreezeTime;
        private const float FREEZE_COOLDOWN = 0.05f;
        
        #region ═══════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        #endregion ════════════════════════════════════════════════════════════
        
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            
            _originalFixedDeltaTime = Time.fixedDeltaTime;
        }
        
        private void OnEnable()
        {
            SubscribeToEvents();
        }
        
        private void OnDisable()
        {
            UnsubscribeFromEvents();
            ResetTimeScale();
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) ResetTimeScale();
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // EVENT SUBSCRIPTIONS - MEVCUT EVENTBUS KULLANIMI
        #endregion ════════════════════════════════════════════════════════════
        
        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<HitStopEvent>(OnHitStopRequest);
        }
        
        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<HitStopEvent>(OnHitStopRequest);
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        #endregion ════════════════════════════════════════════════════════════
        
        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            Freeze(orbitCatchDuration);
        }
        
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            float multiplier = 1f + (e.ComboCount * 0.01f);
            multiplier = Mathf.Min(multiplier, 1.3f);
            Freeze(ricochetDuration * multiplier);
        }
        
        private void OnPerfectLaunch(PerfectLaunchEvent e)
        {
            Freeze(perfectDuration * e.SpeedMultiplier);
        }
        
        private void OnPlayerDied(PlayerDiedEvent e)
        {
            Freeze(deathDuration);
        }
        
        private void OnHitStopRequest(HitStopEvent e)
        {
            Freeze(e.Duration);
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // FREEZE LOGIC
        #endregion ════════════════════════════════════════════════════════════
        
        public void Freeze(float duration)
        {
            if (!hitStopEnabled) return;
            if (_isFrozen) return;
            if (Time.unscaledTime - _lastFreezeTime < FREEZE_COOLDOWN) return;
            
            duration = Mathf.Max(duration, 0.01f);
            
            if (_freezeCoroutine != null)
            {
                StopCoroutine(_freezeCoroutine);
            }
            
            _freezeCoroutine = StartCoroutine(DoFreeze(duration));
        }
        
        private IEnumerator DoFreeze(float duration)
        {
            _isFrozen = true;
            _lastFreezeTime = Time.unscaledTime;
            
            _originalFixedDeltaTime = Time.fixedDeltaTime;
            
            Time.timeScale = 0.0001f;
            Time.fixedDeltaTime = _originalFixedDeltaTime * 0.0001f;
            
            yield return new WaitForSecondsRealtime(duration);
            
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            
            _isFrozen = false;
            _freezeCoroutine = null;
        }
        
        public void ResetTimeScale()
        {
            if (_freezeCoroutine != null)
            {
                StopCoroutine(_freezeCoroutine);
                _freezeCoroutine = null;
            }
            
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
            _isFrozen = false;
        }
        
        public void SetEnabled(bool enabled)
        {
            hitStopEnabled = enabled;
            if (!enabled) ResetTimeScale();
        }
        
        public bool IsFrozen => _isFrozen;
    }
}