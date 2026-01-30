// Assets/_Game/Scripts/Gameplay/Planet/Planet.cs
using UnityEngine;
using System.Collections;
using SparkShot.Core;

namespace SparkShot.Gameplay
{
    /// <summary>
    /// PLANET - GEZEGEN SİSTEMİ
    /// 
    /// Her gezegen tipi farklı davranış sergiler:
    /// → Safe: Güvenli iniş, standart yörünge
    /// → Bouncer: Sektirir, combo başlatır
    /// → Void: Tehlikeli, hasar verir
    /// → Ice: Kaygan, hızlı yörünge
    /// → Lava: Zamanlı tehlike
    /// → Reward: Bonus verir
    /// → Checkpoint: Kayıt noktası
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class Planet : MonoBehaviour
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== GEZEGEN TİPİ ===")]
        [SerializeField] private PlanetType _type = PlanetType.Normal;

        [Header("=== YÖRÜNGE AYARLARI ===")]
        [SerializeField] private float _orbitRadius = 1.5f;
        [SerializeField] private float _catchRadius = 2.5f;
        [SerializeField] private float _orbitSpeed = 150f;
        [SerializeField] private float _orbitSpeedMultiplier = 1f;

        [Header("=== BOUNCER AYARLARI ===")]
        [SerializeField] private float _bounceForce = 1.8f;
        [SerializeField] private float _bounceUpwardBias = 0.6f;
        [SerializeField] private ParticleSystem _bounceParticles;

        [Header("=== TEHLİKE AYARLARI ===")]
        [SerializeField] private float _lavaDamageDelay = 1.5f;
        [SerializeField] private float _voidDamageDelay = 0.5f;
        [SerializeField] private float _blackHolePullStrength = 10f;

        [Header("=== GÖRSEL ===")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private SpriteRenderer _glowRenderer;
        [SerializeField] private TrailRenderer _orbitTrail;
        [SerializeField] private bool _pulseEffect = true;
        [SerializeField] private float _pulseSpeed = 2f;
        [SerializeField] private float _pulseAmount = 0.1f;

        [Header("=== RENKLER ===")]
        [SerializeField] private Color _safeColor = new Color(0.3f, 0.8f, 1f);
        [SerializeField] private Color _bouncerColor = new Color(1f, 0.9f, 0.2f);
        [SerializeField] private Color _voidColor = new Color(0.8f, 0.2f, 0.3f);
        [SerializeField] private Color _iceColor = new Color(0.7f, 0.95f, 1f);
        [SerializeField] private Color _lavaColor = new Color(1f, 0.4f, 0.1f);
        [SerializeField] private Color _rewardColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color _checkpointColor = new Color(0.2f, 1f, 0.5f);

        [Header("=== SES ===")]
        [SerializeField] private AudioClip _landSound;
        [SerializeField] private AudioClip _bounceSound;
        [SerializeField] private AudioClip _dangerSound;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showGizmos = true;

        #endregion

        #region === PRIVATE FIELDS ===

        private CircleCollider2D _collider;
        private bool _hasSparkInOrbit;
        private Coroutine _activeCoroutine;
        private Vector3 _originalScale;
        private float _pulseTimer;
        private AudioSource _audioSource;

        #endregion

        #region === PROPERTIES ===

        public PlanetType Type => _type;
        public float OrbitRadius => _orbitRadius;
        public float CatchRadius => _catchRadius;
        public float OrbitSpeed => _orbitSpeed * _orbitSpeedMultiplier;
        public float OrbitSpeedMultiplier => _orbitSpeedMultiplier;
        public bool HasSparkInOrbit => _hasSparkInOrbit;
        public bool IsDangerous => _type == PlanetType.Void || _type == PlanetType.Lava || _type == PlanetType.BlackHole;
        public bool IsBouncer => _type == PlanetType.Bouncer;

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            CacheComponents();
            SetupCollider();
            _originalScale = transform.localScale;
        }

        private void Start()
        {
            ApplyTypeSettings();
            ApplyVisuals();
        }

        private void Update()
        {
            if (_pulseEffect)
            {
                UpdatePulse();
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _activeCoroutine = null;
        }

        #endregion

        #region === SETUP ===

        private void CacheComponents()
        {
            _collider = GetComponent<CircleCollider2D>();
            
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();
            
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                    _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f;
            }
        }

        private void SetupCollider()
        {
            if (_collider == null)
            {
                _collider = gameObject.AddComponent<CircleCollider2D>();
            }
            _collider.isTrigger = true;
            _collider.radius = _catchRadius;
        }

        private void ApplyTypeSettings()
        {
            switch (_type)
            {
                case PlanetType.Normal:
                    _orbitSpeedMultiplier = 1f;
                    break;

                case PlanetType.Bouncer:
                    _orbitSpeedMultiplier = 0.8f;
                    break;

                case PlanetType.Ice:
                    _orbitSpeedMultiplier = 1.5f; // Hızlı kayma
                    break;

                case PlanetType.Lava:
                    _orbitSpeedMultiplier = 0.9f;
                    break;

                case PlanetType.Void:
                    _orbitSpeedMultiplier = 1.1f;
                    break;

                case PlanetType.BlackHole:
                    _orbitSpeedMultiplier = 0.6f;
                    break;

                default:
                    _orbitSpeedMultiplier = 1f;
                    break;
            }
        }

        private void ApplyVisuals()
        {
            if (_spriteRenderer == null) return;

            Color targetColor = GetColorForType(_type);
            _spriteRenderer.color = targetColor;

            // Glow efekti
            if (_glowRenderer != null)
            {
                Color glowColor = targetColor;
                glowColor.a = 0.3f;
                _glowRenderer.color = glowColor;
            }

            // Orbit trail
            if (_orbitTrail != null)
            {
                _orbitTrail.startColor = targetColor;
                Color endColor = targetColor;
                endColor.a = 0f;
                _orbitTrail.endColor = endColor;
            }
        }

        private Color GetColorForType(PlanetType type)
        {
            return type switch
            {
                PlanetType.Normal => _safeColor,
                PlanetType.Bouncer => _bouncerColor,
                PlanetType.Void => _voidColor,
                PlanetType.Ice => _iceColor,
                PlanetType.Lava => _lavaColor,
                PlanetType.Moving => _safeColor,
                PlanetType.Crumbling => _voidColor,
                _ => _safeColor
            };
        }

        #endregion

        #region === PUBLIC API ===

        public PlanetType GetPlanetType()
        {
            return _type;
        }

        public void SetPlanetType(PlanetType type)
        {
            _type = type;
            ApplyTypeSettings();
            ApplyVisuals();
        }

        public void Initialize(PlanetType type, float orbitRadius = 1.5f, float catchRadius = 2.5f)
        {
            _type = type;
            _orbitRadius = orbitRadius;
            _catchRadius = catchRadius;

            if (_collider != null)
            {
                _collider.radius = _catchRadius;
            }

            ApplyTypeSettings();
            ApplyVisuals();
        }

        #endregion

        #region === COLLISION ===

        //Assets/_Game/Scripts/Gameplay/Planet/Planet.cs
        // SADECE OnTriggerEnter2D metodunu değiştir:

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasSparkInOrbit) return;

            SparkController spark = other.GetComponent<SparkController>();
            if (spark == null) return;

            // DÜZELTME: Idle, Flying veya Aiming durumlarında yakalayabilir
            // Dead durumunda yakalama
            if (spark.CurrentState == SparkState.Dead) return;
            
            // Zaten orbit'teyse yakalama (başka bir gezegende)
            if (spark.CurrentState == SparkState.Orbiting) return;

            HandleSparkEntry(spark);
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            SparkController spark = other.GetComponent<SparkController>();
            if (spark != null)
            {
                _hasSparkInOrbit = false;

                if (_activeCoroutine != null)
                {
                    StopCoroutine(_activeCoroutine);
                    _activeCoroutine = null;
                }
            }
        }

        #endregion

        #region === SPARK HANDLING ===

        private void HandleSparkEntry(SparkController spark)
        {
            switch (_type)
            {
                case PlanetType.Normal:
                case PlanetType.Ice:
                case PlanetType.Moving:
                case PlanetType.Crumbling:
                    CaptureSparkInOrbit(spark);
                    PlaySound(_landSound);
                    break;

                case PlanetType.Bouncer:
                    BounceSparkAway(spark);
                    break;

                case PlanetType.Lava:
                    CaptureSparkInOrbit(spark);
                    PlaySound(_dangerSound);
                    _activeCoroutine = StartCoroutine(LavaDamageRoutine(spark));
                    break;

                case PlanetType.Void:
                    CaptureSparkInOrbit(spark);
                    PlaySound(_dangerSound);
                    _activeCoroutine = StartCoroutine(VoidDamageRoutine(spark));
                    break;

                case PlanetType.BlackHole:
                    _activeCoroutine = StartCoroutine(BlackHolePullRoutine(spark));
                    break;

                default:
                    CaptureSparkInOrbit(spark);
                    break;
            }
        }

        #endregion

        #region === ORBIT ===

        private void CaptureSparkInOrbit(SparkController spark)
        {
            _hasSparkInOrbit = true;
            spark.EnterOrbit(transform, _orbitRadius);

            // Orbit event
            EventBus.Publish(new SparkOrbitEnteredEvent
            {
                PlanetPosition = transform.position,
                OrbitRadius = _orbitRadius
            });
        }

        #endregion

        #region === BOUNCE ===

        private void BounceSparkAway(SparkController spark)
        {
            Rigidbody2D rb = spark.GetComponent<Rigidbody2D>();
            if (rb == null) return;

            // Yansıma yönü hesapla
            Vector2 toSpark = ((Vector2)spark.transform.position - (Vector2)transform.position).normalized;
            Vector2 incomingVelocity = rb.linearVelocity;
            spark.GrantAirCharge();
            Vector2 bounceDirection;
            if (incomingVelocity.magnitude > 0.1f)
            {
                bounceDirection = Vector2.Reflect(incomingVelocity.normalized, toSpark).normalized;
            }
            else
            {
                bounceDirection = toSpark;
            }

            // Yukarı doğru bias ekle
            bounceDirection = (bounceDirection + Vector2.up * _bounceUpwardBias).normalized;

            // Hız hesapla
            float currentSpeed = Mathf.Max(incomingVelocity.magnitude, 12f);
            float newSpeed = currentSpeed * _bounceForce;
            newSpeed = Mathf.Clamp(newSpeed, 18f, 45f);

            rb.linearVelocity = bounceDirection * newSpeed;

            // Ses ve efekt
            PlaySound(_bounceSound);
            SpawnBounceParticles();

            // Ricochet event
            EventBus.Publish(new RicochetTriggeredEvent(
                comboCount: 1,
                position: transform.position,
                intensity: newSpeed / 30f
            ));

            Debug.Log($"[Planet] BOUNCE! Yön: {bounceDirection}, Hız: {newSpeed:F1}");
        }

        private void SpawnBounceParticles()
        {
            if (_bounceParticles != null)
            {
                _bounceParticles.Play();
            }
            else
            {
                // Basit particle burst
                CreateQuickBurst();
            }
        }

        private void CreateQuickBurst()
        {
            // 20-30 parçacık emit et
            for (int i = 0; i < 25; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                float speed = Random.Range(2f, 4f);
                
                // TODO: ParticleManager üzerinden yap
            }
        }

        #endregion

        #region === DANGER ROUTINES ===

        private IEnumerator LavaDamageRoutine(SparkController spark)
        {
            float timer = 0f;

            // Görsel uyarı
            StartCoroutine(DangerPulseRoutine());

            while (timer < _lavaDamageDelay)
            {
                if (!_hasSparkInOrbit || spark.CurrentState != SparkState.Orbiting)
                {
                    yield break;
                }

                timer += Time.deltaTime;
                yield return null;
            }

            if (_hasSparkInOrbit && spark.IsOrbiting)
            {
                spark.Die("Lava");
            }
        }

        private IEnumerator VoidDamageRoutine(SparkController spark)
        {
            float timer = 0f;

            while (timer < _voidDamageDelay)
            {
                if (!_hasSparkInOrbit || spark.CurrentState != SparkState.Orbiting)
                {
                    yield break;
                }

                timer += Time.deltaTime;
                yield return null;
            }

            if (_hasSparkInOrbit && spark.IsOrbiting)
            {
                spark.Die("Void");
            }
        }

        private IEnumerator BlackHolePullRoutine(SparkController spark)
        {
            Rigidbody2D rb = spark.GetComponent<Rigidbody2D>();
            if (rb == null) yield break;

            while (spark.CurrentState == SparkState.Flying)
            {
                Vector2 toCenter = (Vector2)(transform.position - spark.transform.position);
                float distance = toCenter.magnitude;

                if (distance < 0.5f)
                {
                    spark.Die("BlackHole");
                    yield break;
                }

                float pullForce = _blackHolePullStrength / Mathf.Max(distance * distance, 0.5f);
                pullForce = Mathf.Clamp(pullForce, 0f, 25f);

                rb.AddForce(toCenter.normalized * pullForce, ForceMode2D.Force);

                yield return null;
            }
        }

        private IEnumerator DangerPulseRoutine()
        {
            float duration = _lavaDamageDelay;
            float elapsed = 0f;

            Color originalColor = _spriteRenderer.color;
            Color dangerColor = Color.red;

            while (elapsed < duration && _hasSparkInOrbit)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.PingPong(elapsed * 4f, 1f);
                _spriteRenderer.color = Color.Lerp(originalColor, dangerColor, t);
                yield return null;
            }

            _spriteRenderer.color = originalColor;
        }

        #endregion

        #region === VISUAL EFFECTS ===

        private void UpdatePulse()
        {
            _pulseTimer += Time.deltaTime * _pulseSpeed;
            float pulse = 1f + Mathf.Sin(_pulseTimer) * _pulseAmount;
            transform.localScale = _originalScale * pulse;
        }

        #endregion

        #region === AUDIO ===

        private void PlaySound(AudioClip clip)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.PlayOneShot(clip);
        }

        #endregion

        #region === DEBUG ===

        private void OnDrawGizmosSelected()
        {
            if (!_showGizmos) return;

            // Yörünge çizgisi
            Gizmos.color = GetColorForType(_type);
            DrawGizmoCircle(transform.position, _orbitRadius, 32);

            // Yakalama alanı
            Color catchColor = GetColorForType(_type);
            catchColor.a = 0.3f;
            Gizmos.color = catchColor;
            DrawGizmoCircle(transform.position, _catchRadius, 32);

            // Tehlike göstergesi
            if (IsDangerous)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, _catchRadius + 0.2f);
            }
        }

        private void DrawGizmoCircle(Vector3 center, float radius, int segments)
        {
            float angleStep = 360f / segments;
            Vector3 prevPoint = center + new Vector3(radius, 0f, 0f);

            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 newPoint = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                Gizmos.DrawLine(prevPoint, newPoint);
                prevPoint = newPoint;
            }
        }

        #endregion
    }
}