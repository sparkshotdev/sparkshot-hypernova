// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/BoundaryManager.cs
// AÇIKLAMA: Oyun alanı sınırları - Sonsuzluğa uçuşu engeller
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    public class BoundaryManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        public static BoundaryManager Instance { get; private set; }

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR
        // ═══════════════════════════════════════════════════════════════════

        [Header("=== YATAY SINIRLAR ===")]
        [SerializeField] private float leftBoundary = -6f;
        [SerializeField] private float rightBoundary = 6f;

        [Header("=== SEKTİRME AYARLARI ===")]
        [SerializeField] private float bounceForce = 0.7f;
        [SerializeField] private float minBounceSpeed = 5f;

        [Header("=== HEDEF ===")]
        [SerializeField] private Transform player;
        [SerializeField] private Rigidbody2D playerRb;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool showDebug = true;

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE
        // ═══════════════════════════════════════════════════════════════════

        private bool _isActive = true;
        private int _wallHitCombo = 0;
        private float _lastWallHitTime = 0f;
        private float _comboResetTime = 1f;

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
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            Debug.Log("[Boundary] ✅ Initialized");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void FixedUpdate()
        {
            if (!_isActive) return;
            if (player == null || playerRb == null)
            {
                FindPlayer();
                return;
            }

            CheckHorizontalBounds();
            UpdateComboTimer();
        }

        // ═══════════════════════════════════════════════════════════════════
        // PLAYER BULMA
        // ═══════════════════════════════════════════════════════════════════

        private void FindPlayer()
        {
            if (player == null)
            {
                SparkController spark = FindFirstObjectByType<SparkController>();
                if (spark != null)
                {
                    player = spark.transform;
                    playerRb = spark.GetComponent<Rigidbody2D>();
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // SINIR KONTROLÜ
        // ═══════════════════════════════════════════════════════════════════

        private void CheckHorizontalBounds()
        {
            Vector3 pos = player.position;
            Vector2 vel = playerRb.linearVelocity;
            bool bounced = false;
            Vector2 bounceNormal = Vector2.zero;

            // Sol sınır
            if (pos.x < leftBoundary)
            {
                pos.x = leftBoundary + 0.1f;
                
                // Hızı yansıt ve bounce uygula
                float newVelX = Mathf.Abs(vel.x) * bounceForce;
                newVelX = Mathf.Max(newVelX, minBounceSpeed);
                vel.x = newVelX;
                
                bounced = true;
                bounceNormal = Vector2.right;
                
                if (showDebug) Debug.Log("[Boundary] 🔄 Sol duvar sekmesi!");
            }
            // Sağ sınır
            else if (pos.x > rightBoundary)
            {
                pos.x = rightBoundary - 0.1f;
                
                float newVelX = -Mathf.Abs(vel.x) * bounceForce;
                newVelX = Mathf.Min(newVelX, -minBounceSpeed);
                vel.x = newVelX;
                
                bounced = true;
                bounceNormal = Vector2.left;
                
                if (showDebug) Debug.Log("[Boundary] 🔄 Sağ duvar sekmesi!");
            }

            if (bounced)
            {
                // Pozisyon ve hız güncelle
                player.position = pos;
                playerRb.linearVelocity = vel;

                // Combo güncelle
                if (Time.time - _lastWallHitTime < _comboResetTime)
                {
                    _wallHitCombo++;
                }
                else
                {
                    _wallHitCombo = 1;
                }
                _lastWallHitTime = Time.time;

                // Ricochet event yayınla
                EventBus.Publish(new RicochetTriggeredEvent(
                    _wallHitCombo,
                    pos,
                    0.5f + (_wallHitCombo * 0.1f)
                )
                {
                    NewDirection = vel.normalized
                });

                // Impact event yayınla (Juice için)
                EventBus.Publish(new SparkImpactEvent(
                    pos,
                    bounceNormal,
                    vel.magnitude,
                    _wallHitCombo,
                    true
                ));
            }
        }

        private void UpdateComboTimer()
        {
            // Combo süresi dolduysa sıfırla
            if (Time.time - _lastWallHitTime > _comboResetTime && _wallHitCombo > 0)
            {
                _wallHitCombo = 0;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        // ═══════════════════════════════════════════════════════════════════

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            _isActive = (e.NewState == GameState.Playing);
            
            if (e.NewState == GameState.Playing)
            {
                _wallHitCombo = 0;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        public void SetBoundaries(float left, float right)
        {
            leftBoundary = left;
            rightBoundary = right;
        }

        public float LeftBoundary => leftBoundary;
        public float RightBoundary => rightBoundary;

        // ═══════════════════════════════════════════════════════════════════
        // DEBUG
        // ═══════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Sol sınır
            Gizmos.color = Color.red;
            Gizmos.DrawLine(
                new Vector3(leftBoundary, -50f, 0f),
                new Vector3(leftBoundary, 500f, 0f)
            );

            // Sağ sınır
            Gizmos.DrawLine(
                new Vector3(rightBoundary, -50f, 0f),
                new Vector3(rightBoundary, 500f, 0f)
            );
        }
#endif
    }
}