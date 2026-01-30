// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/LostProtectionManager.cs
// VERSİYON: 2.0 (Daha agresif koruma)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    public class LostProtectionManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        public static LostProtectionManager Instance { get; private set; }

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR — DAHA AGRESIF AYARLAR
        // ═══════════════════════════════════════════════════════════════════

        [Header("=== KAYIP TESPİT AYARLARI ===")]
        [Tooltip("Gezegensiz uçuş süresi (saniye) — DÜŞÜRÜLDÜ!")]
        [SerializeField] private float maxTimeWithoutPlanet = 3f;  // 5'ten 3'e

        [Tooltip("Ekran dışında kalma süresi (saniye) — DÜŞÜRÜLDÜ!")]
        [SerializeField] private float maxTimeOffScreen = 2f;  // 3'ten 2'ye

        [Header("=== EKRAN SINIRLARI — GENİŞLETİLDİ ===")]
        [SerializeField] private float screenBoundaryX = 12f;  // 15'ten 12'ye

        [Header("=== HIZLI ÖLÜM ===")]
        [Tooltip("Bu Y'nin altına düşerse ANINDA öl")]
        [SerializeField] private float instantDeathY = -50f;

        [Tooltip("Bu X sınırını aşarsa ANINDA öl")]
        [SerializeField] private float instantDeathX = 20f;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool showDebug = true;

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE
        // ═══════════════════════════════════════════════════════════════════

        private Transform _player;
        private Rigidbody2D _playerRb;
        private SparkController _sparkController;

        private float _timeWithoutPlanet = 0f;
        private float _timeOffScreen = 0f;
        private bool _isInOrbit = false;
        private bool _isActive = false;
        private bool _isDead = false;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            FindPlayer();
            SubscribeToEvents();

            if (showDebug)
                Debug.Log("[LostProtection] ✅ Initialized (v2.0 - Agresif)");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeFromEvents();
        }

        private void Update()
        {
            if (!_isActive || _isDead) return;
            if (_player == null)
            {
                FindPlayer();
                return;
            }

            // Önce anında ölüm kontrolü
            CheckInstantDeath();

            // Sonra zamanlı kontroller
            if (!_isDead)
            {
                CheckLostConditions();
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // PLAYER BULMA
        // ═══════════════════════════════════════════════════════════════════

        private void FindPlayer()
        {
            _sparkController = FindFirstObjectByType<SparkController>();
            if (_sparkController != null)
            {
                _player = _sparkController.transform;
                _playerRb = _sparkController.GetComponent<Rigidbody2D>();
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT ABONELİKLERİ
        // ═══════════════════════════════════════════════════════════════════

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<SparkOrbitExitedEvent>(OnOrbitExited);
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<SparkImpactEvent>(OnSparkImpact);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<SparkOrbitExitedEvent>(OnOrbitExited);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<SparkImpactEvent>(OnSparkImpact);
        }

        // ═══════════════════════════════════════════════════════════════════
        // ANINDA ÖLÜM KONTROLÜ
        // ═══════════════════════════════════════════════════════════════════

        private void CheckInstantDeath()
        {
            Vector3 pos = _player.position;

            // Çok aşağıya düştü
            if (pos.y < instantDeathY)
            {
                TriggerLostDeath("Fell into the Void");
                return;
            }

            // Çok sağa veya sola gitti
            if (Mathf.Abs(pos.x) > instantDeathX)
            {
                TriggerLostDeath("Lost in Space");
                return;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // ZAMANLI KAYIP KONTROLÜ
        // ═══════════════════════════════════════════════════════════════════

        private void CheckLostConditions()
        {
            // Yörüngedeyse timer sıfırla
            if (_isInOrbit)
            {
                ResetTimers();
                return;
            }

            Vector3 pos = _player.position;

            // Ekran dışı mı?
            bool isOffScreen = IsPlayerOffScreen(pos);

            if (isOffScreen)
            {
                _timeOffScreen += Time.deltaTime;
                _timeWithoutPlanet += Time.deltaTime;

                // Void yaklaşma efekti
                float danger = Mathf.Max(
                    _timeOffScreen / maxTimeOffScreen,
                    _timeWithoutPlanet / maxTimeWithoutPlanet
                );
                EventBus.Publish(new VoidApproachingEvent(danger));

                if (showDebug && _timeOffScreen > 1f)
                {
                    Debug.LogWarning($"[LostProtection] ⚠️ Ekran dışı: {_timeOffScreen:F1}s");
                }
            }
            else
            {
                // Ekranda ama yörüngede değil
                _timeWithoutPlanet += Time.deltaTime;
                _timeOffScreen = 0f;
            }

            // Ölüm kontrolleri
            if (_timeOffScreen >= maxTimeOffScreen)
            {
                TriggerLostDeath("Out of Bounds");
            }
            else if (_timeWithoutPlanet >= maxTimeWithoutPlanet)
            {
                TriggerLostDeath("Lost in Space");
            }
        }

        private bool IsPlayerOffScreen(Vector3 pos)
        {
            // Yatay sınır
            if (Mathf.Abs(pos.x) > screenBoundaryX)
                return true;

            // Kamera referansı
            Camera cam = Camera.main;
            if (cam != null)
            {
                float camY = cam.transform.position.y;
                float viewHeight = cam.orthographicSize * 2f;

                // Kameradan çok yukarıda veya aşağıda
                if (pos.y > camY + viewHeight * 1.5f)
                    return true;
                if (pos.y < camY - viewHeight * 1.5f)
                    return true;
            }

            return false;
        }

        private void TriggerLostDeath(string reason)
        {
            if (_isDead) return;

            _isDead = true;
            _isActive = false;

            if (showDebug)
                Debug.Log($"[LostProtection] 💀 {reason}");

            // Ölüm event'i
            EventBus.Publish(new PlayerDiedEvent(
                _player != null ? _player.position : Vector2.zero,
                reason
            ));
        }

        private void ResetTimers()
        {
            _timeWithoutPlanet = 0f;
            _timeOffScreen = 0f;
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        // ═══════════════════════════════════════════════════════════════════

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing)
            {
                _isActive = true;
                _isDead = false;
                ResetTimers();
                FindPlayer();
            }
            else
            {
                _isActive = false;
            }
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            _isInOrbit = true;
            ResetTimers();
        }

        private void OnOrbitExited(SparkOrbitExitedEvent e)
        {
            _isInOrbit = false;
            // Çıkışta timer sıfırla, yeni uçuş başlıyor
            ResetTimers();
        }

        private void OnSparkLaunched(SparkLaunchedEvent e)
        {
            _isInOrbit = false;
            // Fırlatmada timer sıfırla
            ResetTimers();
        }

        private void OnSparkImpact(SparkImpactEvent e)
        {
            // Bir şeye çarptıysa timer sıfırla
            ResetTimers();
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        public void ResetProtection()
        {
            ResetTimers();
            _isActive = true;
            _isDead = false;
            _isInOrbit = false;
        }
        
    }
}