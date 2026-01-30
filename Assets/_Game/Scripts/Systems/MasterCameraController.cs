// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/MasterCameraController.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 4.0 (Akıllı Takip - Aşağı da gider!)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    /// <summary>
    /// MASTER CAMERA CONTROLLER v4.0
    /// - Yukarı takip (normal)
    /// - Aşağı takip (oyuncu çok uzaklaşırsa)
    /// - Akıllı tolerans sistemi
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public class MasterCameraController : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        private static MasterCameraController _instance;
        public static MasterCameraController Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - TAKİP
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("TAKİP AYARLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private Transform _target;

        [SerializeField] 
        private bool _autoFindTarget = true;

        [SerializeField] 
        [Range(1f, 20f)] 
        private float _followSpeed = 8f;

        [SerializeField] 
        private Vector3 _offset = new Vector3(0f, 2f, -10f);

        [SerializeField] 
        private float _minY = -5f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - AKILLI TAKİP (YENİ!)
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("AKILLI TAKİP (Aşağı da gider!)")]
        [Header("══════════════════════════════════════")]

        [SerializeField]
        [Tooltip("Kamera normalde yukarı kilitli mi?")]
        private bool _preferUpward = true;

        [SerializeField]
        [Tooltip("Oyuncu kameradan bu kadar aşağıda kalırsa kamera da iner")]
        [Range(2f, 10f)]
        private float _maxDistanceBelow = 4f;

        [SerializeField]
        [Tooltip("Oyuncu kameradan bu kadar yukarıda kalırsa kamera hızlanır")]
        [Range(2f, 10f)]
        private float _maxDistanceAbove = 3f;

        [SerializeField]
        [Tooltip("Acil durum takip hızı (oyuncu çok uzakta)")]
        [Range(5f, 30f)]
        private float _emergencyFollowSpeed = 15f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - LOOK AHEAD
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("LOOK AHEAD")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private bool _enableLookAhead = true;

        [SerializeField] 
        [Range(0f, 5f)] 
        private float _lookAheadDistance = 2f;

        [SerializeField] 
        [Range(1f, 10f)] 
        private float _lookAheadSpeed = 4f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - SCREEN SHAKE
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("SCREEN SHAKE")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private bool _enableShake = true;

        [SerializeField] 
        [Range(0.1f, 1f)] 
        private float _maxShakeIntensity = 0.5f;

        [SerializeField] 
        [Range(10f, 50f)] 
        private float _shakeFrequency = 25f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - ZOOM
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("ZOOM")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private float _defaultZoom = 5f;

        [SerializeField] 
        private float _aimZoom = 6f;

        [SerializeField] 
        [Range(1f, 10f)] 
        private float _zoomSpeed = 4f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - VOİD
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("VOID PROXIMITY")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private bool _enableVoidShake = true;

        [SerializeField] 
        [Range(0.01f, 0.1f)] 
        private float _voidShakeMax = 0.05f;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - DEBUG
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("DEBUG")]
        [Header("══════════════════════════════════════")]

        [SerializeField] 
        private bool _showDebugLogs = true;

        [SerializeField]
        private bool _showDebugGizmos = true;

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE DEĞİŞKENLER
        // ═══════════════════════════════════════════════════════════════════

        private Camera _camera;
        private Rigidbody2D _targetRb;

        // Follow
        private Vector3 _basePosition;
        private Vector3 _velocity;
        private float _highestY;
        private float _currentLookAhead;
        private float _currentFollowSpeed;

        // Shake
        private float _shakeIntensity;
        private float _shakeDuration;
        private float _shakeTimer;
        private Vector3 _shakeOffset;
        private float _perlinX;
        private float _perlinY;

        // Void
        private float _voidProximity;
        private Vector3 _voidShakeOffset;

        // Zoom
        private float _targetZoom;
        private bool _isAiming;

        // State
        private bool _isInitialized;

        // ═══════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ═══════════════════════════════════════════════════════════════════

        public Transform Target => _target;
        public Camera Camera => _camera;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            // Singleton
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            // Camera
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                _camera = gameObject.AddComponent<Camera>();
            }

            _camera.orthographic = true;
            _camera.orthographicSize = _defaultZoom;
            _targetZoom = _defaultZoom;

            // Perlin seed
            _perlinX = Random.Range(0f, 1000f);
            _perlinY = Random.Range(0f, 1000f);

            _currentFollowSpeed = _followSpeed;
            _isInitialized = true;

            if (_showDebugLogs)
                Debug.Log("[MasterCamera] Awake completed");
        }

        private void Start()
        {
            // Hedef bul
            if (_autoFindTarget && _target == null)
            {
                FindTarget();
            }

            // Event'lere abone ol
            SubscribeToEvents();

            // Başlangıç pozisyonu
            InitializePosition();

            if (_showDebugLogs)
                Debug.Log($"[MasterCamera] Started - Target: {(_target != null ? _target.name : "NULL")}");
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_instance == this) _instance = null;
        }

        private void LateUpdate()
        {
            if (!_isInitialized) return;

            UpdateFollow();
            UpdateShake();
            UpdateVoidShake();
            UpdateZoom();
            ApplyPosition();
        }

        // ═══════════════════════════════════════════════════════════════════
        // HEDEF BULMA
        // ═══════════════════════════════════════════════════════════════════

        private void FindTarget()
        {
            // SparkController ara
            var spark = FindFirstObjectByType<SparkController>();
            if (spark != null)
            {
                SetTarget(spark.transform);
                return;
            }

            // Tag ile ara
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                SetTarget(player.transform);
            }
        }

        public void SetTarget(Transform newTarget)
        {
            _target = newTarget;
            
            if (_target != null)
            {
                _targetRb = _target.GetComponent<Rigidbody2D>();
                InitializePosition();
            }

            if (_showDebugLogs)
                Debug.Log($"[MasterCamera] Target set: {(_target != null ? _target.name : "NULL")}");
        }

        private void InitializePosition()
        {
            if (_target == null) return;

            _basePosition = _target.position + _offset;
            _basePosition.z = _offset.z;
            transform.position = _basePosition;
            _highestY = _basePosition.y;
        }

        // ═══════════════════════════════════════════════════════════════════
        // TAKİP SİSTEMİ (AKILLI - AŞAĞI DA GİDER!)
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateFollow()
        {
            if (_target == null)
            {
                if (_autoFindTarget) FindTarget();
                return;
            }

            // Hedef pozisyon
            Vector3 targetPos = _target.position + _offset;

            // Look ahead (sadece yukarı giderken)
            if (_enableLookAhead && _targetRb != null)
            {
                float targetLA = 0f;
                if (_targetRb.linearVelocity.y > 1f)
                {
                    targetLA = _lookAheadDistance * Mathf.Clamp01(_targetRb.linearVelocity.y / 15f);
                }
                _currentLookAhead = Mathf.Lerp(_currentLookAhead, targetLA, Time.deltaTime * _lookAheadSpeed);
                targetPos.y += _currentLookAhead;
            }

            // ═══════════════════════════════════════════════════════════════
            // AKILLI TAKİP MANTIĞI (YENİ!)
            // ═══════════════════════════════════════════════════════════════

            float currentCameraY = _basePosition.y;
            float targetY = targetPos.y;
            float distanceFromCamera = targetY - currentCameraY;

            // Normal takip hızı
            _currentFollowSpeed = _followSpeed;

            if (_preferUpward)
            {
                // Oyuncu yukarıda → Normal yukarı takip
                if (distanceFromCamera > 0)
                {
                    // Yukarı gidiyoruz, highestY güncelle
                    if (targetY > _highestY)
                    {
                        _highestY = targetY;
                    }

                    // Çok yukarıdaysa hızlan
                    if (distanceFromCamera > _maxDistanceAbove)
                    {
                        _currentFollowSpeed = _emergencyFollowSpeed;
                    }
                }
                // Oyuncu aşağıda → Akıllı aşağı takip
                else if (distanceFromCamera < 0)
                {
                    float distanceBelow = Mathf.Abs(distanceFromCamera);

                    // Oyuncu tolerans mesafesinden fazla aşağıdaysa
                    if (distanceBelow > _maxDistanceBelow)
                    {
                        // ACİL DURUM: Kamerayı aşağı çek!
                        _highestY = targetY + _maxDistanceBelow * 0.5f;
                        _currentFollowSpeed = _emergencyFollowSpeed;

                        if (_showDebugLogs)
                            Debug.Log($"[MasterCamera] 🚨 Acil aşağı takip! Mesafe: {distanceBelow:F1}");
                    }
                    else
                    {
                        // Tolerans içinde, kamerayı biraz tut ama takip et
                        // Lerp ile yumuşak geçiş
                        float lerpFactor = distanceBelow / _maxDistanceBelow;
                        targetPos.y = Mathf.Lerp(currentCameraY, targetY, lerpFactor * 0.5f);
                    }
                }
            }
            else
            {
                // Tercih yok, her yöne eşit takip
                if (Mathf.Abs(distanceFromCamera) > _maxDistanceBelow)
                {
                    _currentFollowSpeed = _emergencyFollowSpeed;
                }
            }

            // Minimum Y kontrolü
            targetPos.y = Mathf.Max(targetPos.y, _minY);

            // Z pozisyonunu koru
            targetPos.z = _offset.z;

            // Smooth follow
            _basePosition = Vector3.SmoothDamp(
                _basePosition, 
                targetPos, 
                ref _velocity, 
                1f / _currentFollowSpeed
            );
        }

        // ═══════════════════════════════════════════════════════════════════
        // SHAKE SİSTEMİ
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateShake()
        {
            if (!_enableShake || _shakeTimer <= 0)
            {
                _shakeOffset = Vector3.zero;
                return;
            }

            _shakeTimer -= Time.deltaTime;

            float time = Time.time * _shakeFrequency;
            float x = (Mathf.PerlinNoise(_perlinX + time, 0f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0f, _perlinY + time) - 0.5f) * 2f;

            float decay = Mathf.Clamp01(_shakeTimer / _shakeDuration);
            float intensity = _shakeIntensity * decay * decay;

            _shakeOffset = new Vector3(x, y, 0f) * intensity;

            if (_shakeTimer <= 0)
            {
                _shakeIntensity = 0f;
                _shakeOffset = Vector3.zero;
            }
        }

        private void UpdateVoidShake()
        {
            if (!_enableVoidShake || _voidProximity < 0.5f)
            {
                _voidShakeOffset = Vector3.zero;
                return;
            }

            float intensity = Mathf.Lerp(0f, _voidShakeMax, (_voidProximity - 0.5f) / 0.5f);
            float time = Time.time * 15f;
            float x = (Mathf.PerlinNoise(time, 0f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0f, time) - 0.5f) * 2f;

            _voidShakeOffset = new Vector3(x, y, 0f) * intensity;
        }

        // ═══════════════════════════════════════════════════════════════════
        // ZOOM SİSTEMİ
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateZoom()
        {
            if (_camera == null) return;
            float target = _isAiming ? _aimZoom : _defaultZoom;
            _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, target, Time.deltaTime * _zoomSpeed);
        }

        // ═══════════════════════════════════════════════════════════════════
        // FİNAL POZİSYON
        // ═══════════════════════════════════════════════════════════════════

        private void ApplyPosition()
        {
            Vector3 final = _basePosition + _shakeOffset + _voidShakeOffset;
            final.z = _offset.z;
            transform.position = final;
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT SİSTEMİ
        // ═══════════════════════════════════════════════════════════════════

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<ScreenShakeEvent>(OnScreenShake);
            EventBus.Subscribe<VoidApproachingEvent>(OnVoidApproaching);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfect);
            EventBus.Subscribe<PlayerDiedEvent>(OnDeath);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<ScreenShakeEvent>(OnScreenShake);
            EventBus.Unsubscribe<VoidApproachingEvent>(OnVoidApproaching);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfect);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnDeath);
        }

        private void OnScreenShake(ScreenShakeEvent e)
        {
            Shake(e.Intensity, e.Duration);
        }

        private void OnVoidApproaching(VoidApproachingEvent e)
        {
            _voidProximity = e.ProximityNormalized;
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing && e.PreviousState != GameState.Paused)
            {
                ResetCamera();
            }
            _isAiming = false;
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            Shake(0.08f, 0.08f);
        }

        private void OnLaunched(SparkLaunchedEvent e)
        {
            Shake(e.WasRicochet ? 0.12f : 0.06f, 0.1f);
        }

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            float i = Mathf.Min(0.1f + e.ComboCount * 0.02f, 0.25f);
            Shake(i, 0.1f);
        }

        private void OnPerfect(PerfectLaunchEvent e)
        {
            Shake(0.15f, 0.12f);
        }

        private void OnDeath(PlayerDiedEvent e)
        {
            Shake(0.4f, 0.3f);
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Ekranı salla
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            if (!_enableShake) return;

            intensity = Mathf.Min(intensity, _maxShakeIntensity);

            if (intensity > _shakeIntensity)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
                _perlinX = Random.Range(0f, 1000f);
                _perlinY = Random.Range(0f, 1000f);
            }
            else
            {
                _shakeIntensity = Mathf.Min(_shakeIntensity + intensity * 0.3f, _maxShakeIntensity);
                _shakeTimer = Mathf.Max(_shakeTimer, duration * 0.5f);
            }
        }

        /// <summary>
        /// Aim modu
        /// </summary>
        public void SetAimMode(bool aiming)
        {
            _isAiming = aiming;
        }

        /// <summary>
        /// Kamerayı sıfırla
        /// </summary>
        public void ResetCamera()
        {
            _highestY = _minY;
            _currentLookAhead = 0f;
            _shakeOffset = Vector3.zero;
            _voidShakeOffset = Vector3.zero;
            _shakeTimer = 0f;
            _shakeIntensity = 0f;
            _voidProximity = 0f;
            _currentFollowSpeed = _followSpeed;

            if (_target != null)
            {
                InitializePosition();
            }

            if (_showDebugLogs)
                Debug.Log("[MasterCamera] Reset completed");
        }

        /// <summary>
        /// Kamerayı anında hedefe ışınla
        /// </summary>
        public void TeleportToTarget()
        {
            if (_target == null) return;

            _basePosition = _target.position + _offset;
            _basePosition.z = _offset.z;
            transform.position = _basePosition;
            _highestY = _basePosition.y;
            _velocity = Vector3.zero;

            if (_showDebugLogs)
                Debug.Log("[MasterCamera] Teleported to target");
        }

        // ═══════════════════════════════════════════════════════════════════
        // GIZMOS
        // ═══════════════════════════════════════════════════════════════════

        private void OnDrawGizmos()
        {
            if (!_showDebugGizmos) return;
            if (_target == null) return;

            // Hedef çizgisi
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, _target.position);

            // Offset göster
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_target.position + _offset, 0.3f);

            // Tolerans bölgeleri
            Vector3 cameraPos = transform.position;

            // Üst tolerans (yeşil)
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Vector3 topZone = cameraPos + Vector3.up * _maxDistanceAbove;
            Gizmos.DrawLine(cameraPos + Vector3.left * 5f, topZone + Vector3.left * 5f);
            Gizmos.DrawLine(cameraPos + Vector3.right * 5f, topZone + Vector3.right * 5f);

            // Alt tolerans (kırmızı)
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Vector3 bottomZone = cameraPos - Vector3.up * _maxDistanceBelow;
            Gizmos.DrawLine(cameraPos + Vector3.left * 5f, bottomZone + Vector3.left * 5f);
            Gizmos.DrawLine(cameraPos + Vector3.right * 5f, bottomZone + Vector3.right * 5f);
        }
    }
}