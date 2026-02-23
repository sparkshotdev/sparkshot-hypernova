// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Gameplay/Planet/MovingPlanetBehavior.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0 — GDD Bölüm 3.4 Uyumlu
// AÇIKLAMA: Hareketli gezegen davranışı.
//           Planet.cs component'i ile aynı GameObject'e eklenir.
//           Sine, Circle, Linear path tiplerini destekler.
//           Spark yakalandığında INTERCEPT trick'i tetiklenir.
//           Orbit sırasında gezegenle birlikte hareket eder (Rigidbody kinematic).
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;
using SparkShot.Systems;

namespace SparkShot.Gameplay
{
    /// <summary>
    /// Hareket patikası türleri (GDD MovementPathType)
    /// </summary>
    public enum MovementPathType
    {
        Sine,       // Yatay sinüs — en yaygın
        Circle,     // Dairesel hareket
        Linear,     // Gidip gelen düz hat
        Vertical    // Dikey sinüs
    }

    /// <summary>
    /// Hareketli gezegen bileşeni.
    /// Planet.cs ile birlikte çalışır — bağımsız, Planet'i değiştirmez.
    ///
    /// Inspector Bağlama:
    ///   Planet_Moving prefab'ına bu script eklenir.
    ///   Planet.cs PlanetType = Moving olarak ayarlanır.
    /// </summary>
    [RequireComponent(typeof(Planet))]
    public class MovingPlanetBehavior : MonoBehaviour
    {
        // ── TUNING ──────────────────────────────────────────────────────────

        [Header("=== HAREKET AYARLARI ===")]
        [SerializeField] private MovementPathType _pathType = MovementPathType.Sine;

        [Tooltip("Hareket hızı (birim/saniye)")]
        [SerializeField, Range(0.5f, 6f)]
        private float _moveSpeed = 2f;

        [Tooltip("Salınım genişliği (birim)")]
        [SerializeField, Range(1f, 6f)]
        private float _amplitude = 3f;

        [Tooltip("Başlangıç faz ofseti (0-1, farklı gezegenler senkronize olmasın)")]
        [SerializeField, Range(0f, 1f)]
        private float _phaseOffset = 0f;

        [Tooltip("Circle hareket için dönüş yönü (1 = CCW, -1 = CW)")]
        [SerializeField] private int _circleDirection = 1;

        [Header("=== DURUM GÖSTERGESİ ===")]
        [Tooltip("Hareket yönünü gösteren ok görsel")]
        [SerializeField] private GameObject _directionIndicator;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showGizmos = true;

        // ── PRIVATE ─────────────────────────────────────────────────────────

        private Vector3 _originPosition;   // Başlangıç noktası
        private float   _timer;
        private bool    _hasSparkInOrbit;

        // ── LIFECYCLE ───────────────────────────────────────────────────────

        private void Awake()
        {
            _originPosition = transform.position;
            _timer = _phaseOffset * Mathf.PI * 2f;   // Faz offsetini zamana çevir
        }

        private void OnEnable()
        {
            _originPosition = transform.position;
            _timer = _phaseOffset * Mathf.PI * 2f;
            EventBus.Subscribe<SparkOrbitEnteredEvent> (OnOrbitEntered);
            EventBus.Subscribe<SparkOrbitExitedEvent>  (OnOrbitExited);
            EventBus.Subscribe<PlayerDiedEvent>        (OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<SparkOrbitExitedEvent> (OnOrbitExited);
            EventBus.Unsubscribe<PlayerDiedEvent>       (OnPlayerDied);
        }

        private void Update()
        {
            if (!IsGamePlaying()) return;

            _timer += Time.deltaTime * _moveSpeed;
            UpdatePosition();
            UpdateDirectionIndicator();
        }

        // ── HAREKET ─────────────────────────────────────────────────────────

        private void UpdatePosition()
        {
            Vector3 newPosition = _pathType switch
            {
                MovementPathType.Sine     => SinePath(),
                MovementPathType.Circle   => CirclePath(),
                MovementPathType.Linear   => LinearPath(),
                MovementPathType.Vertical => VerticalSinePath(),
                _                         => SinePath()
            };

            transform.position = newPosition;
        }

        private Vector3 SinePath()
            => _originPosition + Vector3.right * (Mathf.Sin(_timer) * _amplitude);

        private Vector3 VerticalSinePath()
            => _originPosition + Vector3.up * (Mathf.Sin(_timer) * _amplitude * 0.5f);

        private Vector3 CirclePath()
        {
            float x = Mathf.Cos(_timer * _circleDirection) * _amplitude;
            float y = Mathf.Sin(_timer) * _amplitude * 0.5f;
            return _originPosition + new Vector3(x, y, 0f);
        }

        private Vector3 LinearPath()
        {
            // PingPong: 0 → amplitude → 0 → -amplitude → 0 …
            float t = Mathf.PingPong(_timer, 1f) * 2f - 1f;
            return _originPosition + Vector3.right * (t * _amplitude);
        }

        // ── EVENT HANDLERS ───────────────────────────────────────────────────

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            // Bu gezegenin orbit event'i mi?
            if (Vector2.Distance(e.PlanetPosition, transform.position) > 0.5f) return;

            _hasSparkInOrbit = true;

            // INTERCEPT trick tetikle
            EventBus.Publish(new MovingPlanetHitEvent(transform.position));

            // Hareket hızını yavaşlat (orbit sırasında daha kolay)
            // (opsiyonel: _moveSpeed *= 0.5f)
        }

        private void OnOrbitExited(SparkOrbitExitedEvent e)
        {
            _hasSparkInOrbit = false;
        }

        private void OnPlayerDied(PlayerDiedEvent _)
        {
            _hasSparkInOrbit = false;
        }

        // ── HELPERS ─────────────────────────────────────────────────────────

        private bool IsGamePlaying()
        {
            return GameManager.HasInstance && GameManager.Instance.IsPlaying;
        }

        private void UpdateDirectionIndicator()
        {
            if (_directionIndicator == null) return;

            // Hareket yönünü ok olarak göster
            Vector3 velocity = (transform.position - (_originPosition +
                                GetPreviousPosition())) ;

            if (velocity.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                _directionIndicator.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private Vector3 GetPreviousPosition()
        {
            float prevTimer = _timer - Time.deltaTime * _moveSpeed;
            return _pathType switch
            {
                MovementPathType.Sine => Vector3.right * (Mathf.Sin(prevTimer) * _amplitude),
                _                     => Vector3.zero
            };
        }

        /// <summary>
        /// Gezegen pool'a iade edilmeden önce sıfırla.
        /// PlanetPool.Despawn() sonrası çağrılır.
        /// </summary>
        public void ResetForPool()
        {
            _timer           = _phaseOffset * Mathf.PI * 2f;
            _hasSparkInOrbit = false;
        }

        // ── DEBUG ────────────────────────────────────────────────────────────

        private void OnDrawGizmos()
        {
            if (!_showGizmos) return;

            Gizmos.color = new Color(0f, 1f, 1f, 0.4f);

            Vector3 origin = Application.isPlaying ? _originPosition : transform.position;

            switch (_pathType)
            {
                case MovementPathType.Sine:
                case MovementPathType.Linear:
                    // Yatay çizgi
                    Gizmos.DrawLine(origin + Vector3.left  * _amplitude,
                                    origin + Vector3.right * _amplitude);
                    break;

                case MovementPathType.Circle:
                    // Daire
                    DrawGizmoCircle(origin, _amplitude, 32);
                    break;

                case MovementPathType.Vertical:
                    Gizmos.DrawLine(origin + Vector3.down * (_amplitude * 0.5f),
                                    origin + Vector3.up   * (_amplitude * 0.5f));
                    break;
            }

            // Origin noktası
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin, 0.15f);
        }

        private static void DrawGizmoCircle(Vector3 center, float radius, int segments)
        {
            float step = 360f / segments;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * step * Mathf.Deg2Rad;
                Vector3 next = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius * 0.5f, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
