using UnityEngine;
using SparkShot.Core;
using SparkShot.Input;
using System.Collections;

namespace SparkShot.Gameplay
{
    public enum SparkState
    {
        Idle,
        Orbiting,
        Flying,
        Aiming,
        Dead
    }

    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class SparkController : MonoBehaviour
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== HAREKET ===")]
        [SerializeField] private float _launchForceMultiplier = 20f;
        [SerializeField] private float _airDashForceMultiplier = 25f; // YENİ: Havada fırlatma gücü
        [SerializeField] private float _maxVelocity = 30f;
        [SerializeField] private float _ricochetBonus = 1.4f;

        [Header("=== YÖRÜNGE ===")]
        [SerializeField] private float _orbitSpeed = 120f;
        [SerializeField] private float _orbitEntryTime = 0.35f;
        [SerializeField] private float _minOrbitRadius = 1.2f;

        [Header("=== NİŞAN ===")]
        [SerializeField] private LineRenderer _aimLine;
        [SerializeField] private GameObject _aimArrow;
        [SerializeField] private int _trajectoryPoints = 30;
        [SerializeField] private float _trajectoryTimeStep = 0.05f;
        [SerializeField] private float _aimSlowMotion = 0.3f; // Yörüngede yavaşlama
        [SerializeField] private float _airDashSlowMotion = 0.05f; // YENİ: Havada Matrix yavaşlaması

        [Header("=== GÖRSEL ===")]
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private Color _normalColor = Color.cyan;
        [SerializeField] private Color _chargedColor = new Color(1f, 0.8f, 0f); // YENİ: Şarj rengi (Altın)

        [Header("=== SQUASH & STRETCH (JÖLE) ===")]
        [SerializeField] private float _squashScaleX = 1.3f;
        [SerializeField] private float _squashScaleY = 0.7f;
        [SerializeField] private float _stretchScaleX = 0.7f;
        [SerializeField] private float _stretchScaleY = 1.3f;
        [SerializeField] private float _squashDuration = 0.08f;
        [SerializeField] private float _returnDuration = 0.15f;
        [SerializeField] private AnimationCurve _squashCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("=== HITSTOP ===")]
        [SerializeField] private bool _enableHitStop = true;
        [SerializeField] private float _hitStopDuration = 0.04f;
        [SerializeField] private float _hitStopTimeScale = 0.05f;

        [Header("=== IMPACT FEEDBACK ===")]
        [SerializeField] private float _minImpactForce = 5f;
        [SerializeField] private ParticleSystem _impactParticles;

        [Header("=== TRAIL ===")]
        [SerializeField] private Gradient _trailGradient;

        [Header("=== DEBUG ===")]
        [SerializeField] private SparkState _currentState = SparkState.Idle;
        [SerializeField] private bool _showDebugInfo = true;

        #endregion

        #region === PRIVATE FIELDS ===

                // Bug fix: Çoklu fırlatma önleme
        private bool _hasInitialLaunched = false;
        private bool _isInputLocked = false;
        private float _inputLockTimer = 0f;
        private Rigidbody2D _rb;
        private Transform _currentPlanet;
        private float _currentOrbitRadius;
        private float _currentOrbitAngle;
        private int _orbitDirection = 1;
        private float _orbitEntryTimer;
        private int _ricochetCombo;
        private bool _isSubscribed;
        private float _originalTimeScale = 1f;

        // Aim Direction (LumaLightBeam için)
        private Vector2 _currentAimDirection;
        private float _currentAimPower;

        // Luma Light Beam referansı
        private LumaLightBeam _lumaLightBeam;

        // Squash & Stretch
        private Transform _spriteTransform;
        private SpriteRenderer _spriteRenderer;
        private Vector3 _originalScale;
        private Coroutine _squashCoroutine;
        private bool _isSquashing = false;

        // Wall Collision Tracking
        private int _wallBounceCombo = 0;
        private float _lastWallBounceTime = 0f;
        private float _wallBounceComboWindow = 1.5f;

        // YENİ: Air Dash Durumu
        private bool _hasAirCharge = false;

        #endregion

        #region === PROPERTIES ===

        public SparkState CurrentState => _currentState;
        public bool IsOrbiting => _currentState == SparkState.Orbiting;
        public bool CanLaunch => _currentState == SparkState.Orbiting || _currentState == SparkState.Aiming;
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public Transform CurrentPlanet => _currentPlanet;
        public Vector2 AimDirection => _currentAimDirection;
        public float AimPower => _currentAimPower;

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            SetupAimLine();
            
            // Sprite & Scale Cache
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _spriteTransform = _spriteRenderer != null ? _spriteRenderer.transform : transform;
            _originalScale = _spriteTransform.localScale;

            SetupTrailGradient();
        }

                private void Start()
        {   
            SubscribeToInput();
            
            _lumaLightBeam = FindFirstObjectByType<LumaLightBeam>();
            
            if (_lumaLightBeam != null && _showDebugInfo)
            {
                Debug.Log("[Spark] LumaLightBeam bulundu ve bağlandı!");
            }

            // BUG FIX: InitialLaunch'ı sadece bir kez çalıştır
            _hasInitialLaunched = false;
            StartCoroutine(SafeInitialLaunch());
        }

        
        private IEnumerator SafeInitialLaunch()
        {
            // Zaten başlatıldıysa çık
            if (_hasInitialLaunched)
            {
                yield break;
            }

            // GameManager hazır olana kadar bekle
            float timeout = 5f;
            float elapsed = 0f;

            while ((!GameManager.HasInstance || !GameManager.Instance.IsPlaying) && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Timeout olduysa çık
            if (elapsed >= timeout)
            {
                if (_showDebugInfo)
                    Debug.LogWarning("[Spark] SafeInitialLaunch timeout!");
                yield break;
            }

            // Eğer hala Idle'daysa ve daha önce fırlatılmadıysa
            if (_currentState == SparkState.Idle && !_hasInitialLaunched)
            {
                _hasInitialLaunched = true;
                _rb.bodyType = RigidbodyType2D.Dynamic;
                _rb.linearVelocity = Vector2.up * 5f; // Hafif yukarı itme
                SetState(SparkState.Flying);
                
                // Kısa input kilidi (yanlışlıkla fırlatma önleme)
                _isInputLocked = true;
                _inputLockTimer = 0.3f;
                
                if (_showDebugInfo)
                    Debug.Log("[Spark] Initial launch - Flying state activated");
            }
        }
        private void OnDestroy()
        {
            UnsubscribeFromInput();
            Time.timeScale = 1f;
        }

                private void Update()
        {
            if (!GameManager.HasInstance) return;
            if (!GameManager.Instance.IsPlaying) return;

            // Input lock timer
            if (_isInputLocked)
            {
                _inputLockTimer -= Time.deltaTime;
                if (_inputLockTimer <= 0)
                {
                    _isInputLocked = false;
                }
            }

            switch (_currentState)
            {
                case SparkState.Orbiting:
                    UpdateOrbit();
                    break;
                    
                case SparkState.Aiming:
                    if (_currentPlanet != null) UpdateOrbit();
                    UpdateAimVisuals();
                    UpdateLumaLightBeam();
                    break;
            }

            if (_orbitEntryTimer > 0f)
            {
                _orbitEntryTimer -= Time.unscaledDeltaTime;
            }

            UpdateChargeVisuals();
            PublishHeightChanged();
        }

        private void FixedUpdate()
        {
            if (_currentState == SparkState.Flying)
            {
                // Hız limiti
                if (_rb.linearVelocity.magnitude > _maxVelocity)
                {
                    _rb.linearVelocity = _rb.linearVelocity.normalized * _maxVelocity;
                }
            }
        }

        #endregion

        #region === SETUP & INPUT ===

        private void SetupAimLine()
        {
            if (_aimLine == null)
            {
                GameObject lineObj = new GameObject("AimLine");
                lineObj.transform.SetParent(transform);
                _aimLine = lineObj.AddComponent<LineRenderer>();
            }

            _aimLine.positionCount = 0;
            _aimLine.startWidth = 0.15f;
            _aimLine.endWidth = 0.05f;
            _aimLine.material = new Material(Shader.Find("Sprites/Default"));
            _aimLine.startColor = new Color(1f, 1f, 0f, 0.8f);
            _aimLine.endColor = new Color(1f, 0.5f, 0f, 0.2f);
            _aimLine.useWorldSpace = true;
            _aimLine.sortingOrder = 100;
            _aimLine.enabled = false;
        }

        private void SubscribeToInput()
        {
            if (_isSubscribed) return;
            if (!InputManager.HasInstance) return;

            InputManager.Instance.OnAimStarted += HandleAimStarted;
            InputManager.Instance.OnAimUpdated += HandleAimUpdated;
            InputManager.Instance.OnLaunched += HandleLaunch;
            InputManager.Instance.OnAimCancelled += HandleAimCancelled;
            _isSubscribed = true;
        }

        private void UnsubscribeFromInput()
        {
            if (!_isSubscribed) return;
            if (!InputManager.HasInstance) return;

            var instance = InputManager.Instance;
            if (instance == null) return;

            instance.OnAimStarted -= HandleAimStarted;
            instance.OnAimUpdated -= HandleAimUpdated;
            instance.OnLaunched -= HandleLaunch;
            instance.OnAimCancelled -= HandleAimCancelled;
            _isSubscribed = false;
        }

        #endregion

        #region === ORBIT SYSTEM ===

        public void EnterOrbit(Transform planet, float radius)
        {
            _currentPlanet = planet;
            _currentOrbitRadius = Mathf.Max(radius, _minOrbitRadius);

            Vector2 toSpark = (Vector2)(transform.position - planet.position);
            _currentOrbitAngle = Mathf.Atan2(toSpark.y, toSpark.x) * Mathf.Rad2Deg;

            Vector2 tangent = new Vector2(-toSpark.y, toSpark.x).normalized;
            _orbitDirection = Vector2.Dot(_rb.linearVelocity, tangent) >= 0 ? 1 : -1;

            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.bodyType = RigidbodyType2D.Kinematic;

            _orbitEntryTimer = _orbitEntryTime;
            
            // Yörüngeye girince şarjı SIFIRLA (Sadece Bouncer verir)
            _hasAirCharge = false; 

            SetState(SparkState.Orbiting);

            EventBus.Publish(new SparkOrbitEnteredEvent
            {
                Planet = planet,
                OrbitRadius = radius
            });
        }

        private void UpdateOrbit()
        {
            if (_currentPlanet == null) return;

            _currentOrbitAngle += _orbitSpeed * _orbitDirection * Time.deltaTime;
            
            if (_currentOrbitAngle > 360f) _currentOrbitAngle -= 360f;
            if (_currentOrbitAngle < 0f) _currentOrbitAngle += 360f;

            float rad = _currentOrbitAngle * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _currentOrbitRadius;
            
            transform.position = (Vector2)_currentPlanet.position + offset;

            float facingAngle = _currentOrbitAngle + (_orbitDirection > 0 ? 90f : -90f);
            transform.rotation = Quaternion.Euler(0, 0, facingAngle);
        }

        #endregion

        #region === AIM SYSTEM (HYPER-DASH ENTEGRE) ===

                private void HandleAimStarted()
        {
            // Input kilitliyse işleme
            if (_isInputLocked) return;

            // 1. Durum: Yörüngedeyiz -> Normal Aim
            if (_currentState == SparkState.Orbiting)
            {
                StartAiming(_aimSlowMotion);
            }
            // 2. Durum: Havada Uçuyoruz VE Şarjımız Var -> HYPER DASH
            else if (_currentState == SparkState.Flying && _hasAirCharge)
            {
                if (_showDebugInfo)
                    Debug.Log("[Spark] HAVADA NİŞAN (HYPER-DASH) BAŞLADI!");
                StartAiming(_airDashSlowMotion);
            }
        }


        private void StartAiming(float slowMotionFactor)
        {
            SetState(SparkState.Aiming);
            
            _originalTimeScale = Time.timeScale;
            Time.timeScale = slowMotionFactor;

            if (_aimLine != null) _aimLine.enabled = true;
            if (_aimArrow != null) _aimArrow.SetActive(true);

            if (_lumaLightBeam != null)
            {
                _lumaLightBeam.StartAiming(Vector2.up);
            }
        }

        private void HandleAimUpdated(Vector2 direction, float power)
        {
            _currentAimDirection = direction;
            _currentAimPower = power;
        }

        private void UpdateAimVisuals()
        {
            if (!InputManager.HasInstance) return;

            Vector2 aimDir = InputManager.Instance.AimDirection;
            float aimPower = InputManager.Instance.AimPower;

            _currentAimDirection = aimDir;
            _currentAimPower = aimPower;

            if (aimDir == Vector2.zero || aimPower < 0.1f)
            {
                if (_aimLine != null) _aimLine.positionCount = 0;
                if (_aimArrow != null) _aimArrow.SetActive(false);
                return;
            }

            DrawTrajectory(aimDir, aimPower);
            UpdateAimArrow(aimDir, aimPower);
        }

        private void UpdateLumaLightBeam()
        {
            if (_lumaLightBeam == null) return;
            if (_currentAimDirection == Vector2.zero) return;

            _lumaLightBeam.UpdateAim(_currentAimDirection);
        }

        private void DrawTrajectory(Vector2 direction, float power)
        {
            if (_aimLine == null) return;

            Vector2 startPos = transform.position;
            // Havada veya yerde farklı güç çarpanı kullan
            float multiplier = (_currentPlanet == null) ? _airDashForceMultiplier : _launchForceMultiplier;
            Vector2 velocity = direction * multiplier * power;

            _aimLine.positionCount = _trajectoryPoints;

            for (int i = 0; i < _trajectoryPoints; i++)
            {
                float t = i * _trajectoryTimeStep;
                Vector2 point = startPos + velocity * t; // Basit fizik (Yerçekimi yok)
                _aimLine.SetPosition(i, new Vector3(point.x, point.y, 0));
            }

            Color startColor = Color.Lerp(Color.yellow, Color.red, power);
            startColor.a = 0.8f;
            _aimLine.startColor = startColor;
            _aimLine.endColor = new Color(startColor.r, startColor.g, startColor.b, 0.1f);
        }

        private void UpdateAimArrow(Vector2 direction, float power)
        {
            if (_aimArrow == null) return;

            _aimArrow.SetActive(true);
            float distance = 0.8f + power * 0.5f;
            Vector3 arrowPos = transform.position + (Vector3)(direction * distance);
            _aimArrow.transform.position = arrowPos;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            _aimArrow.transform.rotation = Quaternion.Euler(0, 0, angle);

            float scale = 0.3f + power * 0.4f;
            _aimArrow.transform.localScale = new Vector3(scale, scale * 0.5f, scale);
        }

        private void HandleAimCancelled()
        {
            if (_currentState != SparkState.Aiming) return;

            Time.timeScale = 1f;
            HideAimVisuals();

            if (_lumaLightBeam != null) _lumaLightBeam.StopAiming();

            _currentAimDirection = Vector2.zero;
            _currentAimPower = 0f;

            // Eğer gezegen yoksa (Havadaysak) uçmaya devam et
            if (_currentPlanet == null)
            {
                SetState(SparkState.Flying);
            }
            else
            {
                SetState(SparkState.Orbiting);
            }
        }

        private void HideAimVisuals()
        {
            if (_aimLine != null)
            {
                _aimLine.positionCount = 0;
                _aimLine.enabled = false;
            }
            if (_aimArrow != null)
            {
                _aimArrow.SetActive(false);
            }
        }

        #endregion

        #region === LAUNCH SYSTEM (HYPER-DASH UYUMLU) ===

                private void HandleLaunch(Vector2 direction, float power)
        {
            // Input kilitliyse işleme
            if (_isInputLocked) return;

            if (_currentState != SparkState.Aiming) return;
            
            if (power < 0.1f)
            {
                HandleAimCancelled();
                return;
            }

            Time.timeScale = 1f;
            if (_lumaLightBeam != null) _lumaLightBeam.StopAiming();

            // 1. Gezegenden Çıkış
            if (_currentPlanet != null)
            {
                bool isRicochet = _orbitEntryTimer > 0f;
                ExitOrbit(direction, power, isRicochet);
            }
            // 2. Havada Atış (Hyper-Dash)
            else if (_hasAirCharge)
            {
                PerformAirDash(direction, power);
            }
        }

        public void ExitOrbit(Vector2 direction, float power, bool isRicochet = false)
        {
            if (_currentPlanet == null) return;

            HideAimVisuals();
            _currentAimDirection = Vector2.zero;
            _currentAimPower = 0f;

            _rb.bodyType = RigidbodyType2D.Dynamic;

            float force = _launchForceMultiplier * power;

            if (isRicochet)
            {
                force *= _ricochetBonus;
                _ricochetCombo++;
                EventBus.Publish(new RicochetTriggeredEvent { NewDirection = direction, ComboCount = _ricochetCombo });
            }
            else
            {
                _ricochetCombo = 0;
            }

            _rb.linearVelocity = direction * force;
            transform.rotation = Quaternion.identity;

            // Squash & Stretch: Uzama
            TriggerStretch(direction);

            EventBus.Publish(new SparkOrbitExitedEvent { Planet = _currentPlanet, WasPerfect = isRicochet });
            EventBus.Publish(new SparkLaunchedEvent { Direction = direction, Power = power, WasRicochet = isRicochet });

            _currentPlanet = null;
            SetState(SparkState.Flying);
        }

        // YENİ METOT: Havada Fırlatma
        private void PerformAirDash(Vector2 dir, float power)
        {
            HideAimVisuals();
            _hasAirCharge = false; // Hakkını ye
            _currentAimDirection = Vector2.zero;
            _currentAimPower = 0f;

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.linearVelocity = Vector2.zero; // Önceki hızı sil (Net dönüş)

            float force = _airDashForceMultiplier * power;
            _rb.linearVelocity = dir * force;
            transform.rotation = Quaternion.identity;

            // Efektler
            TriggerStretch(dir);
            
            // Event (Combo devam etsin diye Ricochet sayılabilir veya ayrı bir AirDash event'i olabilir)
            EventBus.Publish(new SparkLaunchedEvent { Direction = dir, Power = power, WasRicochet = true });

            SetState(SparkState.Flying);
            Debug.Log("[Spark] HYPER-DASH AKTİF!");
        }

        #endregion

        #region === STATE & VISUALS ===

        private void SetState(SparkState newState)
        {
            if (_currentState == newState) return;
            
            var oldState = _currentState;
            _currentState = newState;

            if (_trail != null)
            {
                _trail.emitting = newState == SparkState.Flying;
            }
        }

        public void Die(string cause)
        {
            if (_currentState == SparkState.Dead) return;

            Time.timeScale = 1f;
            SetState(SparkState.Dead);
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;

            HideAimVisuals();
            if (_lumaLightBeam != null) _lumaLightBeam.StopAiming();

            EventBus.Publish(new PlayerDiedEvent { Cause = cause, FinalHeight = transform.position.y });
        }

        // YENİ: Şarj durumunu gösteren renk değişimi
        private void UpdateChargeVisuals()
        {
            if (_spriteRenderer == null) return;
            
            Color targetColor = _hasAirCharge ? _chargedColor : _normalColor;
            _spriteRenderer.color = Color.Lerp(_spriteRenderer.color, targetColor, Time.deltaTime * 5f);
        }

        // YENİ: Bouncer gezegenden şarj alma
        public void GrantAirCharge()
        {
            _hasAirCharge = true;
            Debug.Log("[Spark] CHARGE ALINDI! Havada atış hazır.");
            
            // Görsel Punch (Büyüme)
            if (_squashCoroutine != null) StopCoroutine(_squashCoroutine);
            _squashCoroutine = StartCoroutine(ChargePulseRoutine());
        }

        private IEnumerator ChargePulseRoutine()
        {
            float t = 0;
            while(t < 0.2f)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(_originalScale, _originalScale * 1.4f, t / 0.2f);
                yield return null;
            }
            transform.localScale = _originalScale;
        }

        #endregion

        #region === SQUASH & STRETCH ===

        private void TriggerSquash(Vector2 impactNormal, float impactForce)
        {
            if (_squashCoroutine != null) StopCoroutine(_squashCoroutine);
            _squashCoroutine = StartCoroutine(SquashRoutine(impactNormal, impactForce));
        }

        private void TriggerStretch(Vector2 direction)
        {
            if (_squashCoroutine != null) StopCoroutine(_squashCoroutine);
            _squashCoroutine = StartCoroutine(StretchRoutine(direction));
        }

        private IEnumerator SquashRoutine(Vector2 impactNormal, float impactForce)
        {
            _isSquashing = true;
            float angle = Mathf.Atan2(impactNormal.y, impactNormal.x) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0, 0, angle - 90f);

            Vector3 squashScale = new Vector3(_originalScale.x * _squashScaleX, _originalScale.y * _squashScaleY, 1f);
            float intensity = Mathf.Clamp01(impactForce / 20f);
            squashScale = Vector3.Lerp(_originalScale, squashScale, intensity);

            float elapsed = 0f;
            Vector3 startScale = _spriteTransform.localScale;
            Quaternion startRotation = _spriteTransform.rotation;

            while (elapsed < _squashDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = _squashCurve.Evaluate(elapsed / _squashDuration);
                _spriteTransform.localScale = Vector3.Lerp(startScale, squashScale, t);
                _spriteTransform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);
                yield return null;
            }

            elapsed = 0f;
            startScale = _spriteTransform.localScale;
            while (elapsed < _returnDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = _squashCurve.Evaluate(elapsed / _returnDuration);
                _spriteTransform.localScale = Vector3.Lerp(startScale, _originalScale, t);
                _spriteTransform.rotation = Quaternion.Slerp(targetRotation, Quaternion.identity, t);
                yield return null;
            }

            _spriteTransform.localScale = _originalScale;
            _spriteTransform.rotation = Quaternion.identity;
            _isSquashing = false;
        }

        private IEnumerator StretchRoutine(Vector2 direction)
        {
            _isSquashing = true;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0, 0, angle - 90f);

            Vector3 stretchScale = new Vector3(_originalScale.x * _stretchScaleX, _originalScale.y * _stretchScaleY, 1f);
            _spriteTransform.localScale = stretchScale;
            _spriteTransform.rotation = targetRotation;

            float elapsed = 0f;
            while (elapsed < _returnDuration)
            {
                elapsed += Time.deltaTime;
                float t = _squashCurve.Evaluate(elapsed / _returnDuration);
                _spriteTransform.localScale = Vector3.Lerp(stretchScale, _originalScale, t);
                _spriteTransform.rotation = Quaternion.Slerp(targetRotation, Quaternion.identity, t);
                yield return null;
            }

            _spriteTransform.localScale = _originalScale;
            _spriteTransform.rotation = Quaternion.identity;
            _isSquashing = false;
        }

        #endregion

        #region === COLLISION ===

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_currentState != SparkState.Flying) return;

            ContactPoint2D contact = collision.GetContact(0);
            Vector2 impactNormal = contact.normal;
            float impactForce = collision.relativeVelocity.magnitude;

            if (impactForce < _minImpactForce) return;

            if (Time.time - _lastWallBounceTime < _wallBounceComboWindow) _wallBounceCombo++;
            else _wallBounceCombo = 1;
            _lastWallBounceTime = Time.time;

            TriggerSquash(impactNormal, impactForce);

            if (_enableHitStop)
            {
                // HitStopEvent için EventBus tanımı gerekebilir veya doğrudan TimeScale yapabilirsiniz.
                // Şimdilik basit tutuyoruz.
            }

            if (_impactParticles != null)
            {
                _impactParticles.transform.position = contact.point;
                _impactParticles.transform.rotation = Quaternion.LookRotation(Vector3.forward, impactNormal);
                _impactParticles.Play();
            }

            EventBus.Publish(new RicochetTriggeredEvent 
            { 
                ComboCount = _wallBounceCombo, 
                Position = contact.point, 
                Intensity = impactForce 
            });
        }

        #endregion

        #region === PUBLIC API ===

        public Planet GetCurrentPlanet() => _currentPlanet != null ? _currentPlanet.GetComponent<Planet>() : null;
        public void SetLumaLightBeam(LumaLightBeam luma) => _lumaLightBeam = luma;

        private void SetupTrailGradient()
        {
            if (_trail == null) return;
            if (_trailGradient == null || _trailGradient.colorKeys.Length == 0)
            {
                _trailGradient = new Gradient();
                _trailGradient.SetKeys(
                    new GradientColorKey[] { new GradientColorKey(Color.cyan, 0f), new GradientColorKey(Color.magenta, 1f) },
                    new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
                );
            }
            _trail.colorGradient = _trailGradient;
        }

        private void PublishHeightChanged()
        {
            if (GameManager.HasInstance)
            {
                EventBus.Publish(new HeightChangedEvent
                {
                    CurrentHeight = transform.position.y,
                    MaxHeight = GameManager.Instance.MaxHeight
                });
            }
        }

        #endregion

        #region === DEBUG ===

        private void OnDrawGizmos()
        {
            if (!_showDebugInfo) return;
            if (_currentPlanet != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(_currentPlanet.position, _currentOrbitRadius);
            }
        }

        #endregion


        // SparkController.cs içine eklenecek metodlar

                #region === RESTART SUPPORT ===



        /// <summary>
        /// Yeni run için Spark'ı sıfırlar
        /// </summary>
                public void ResetSpark(Vector3 position)
        {
            // Mevcut coroutine'leri durdur
            StopAllCoroutines();
            
            transform.position = position;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.bodyType = RigidbodyType2D.Dynamic;
            
            _currentPlanet = null;
            _hasAirCharge = false;
            _ricochetCombo = 0;
            
            // BUG FIX: Flag'leri sıfırla
            _hasInitialLaunched = false;
            _isInputLocked = false;
            _inputLockTimer = 0f;
            
            SetState(SparkState.Idle);
            
            // Yeniden input'a abone ol
            if (!_isSubscribed)
            {
                SubscribeToInput();
            }
            
            _lumaLightBeam = FindFirstObjectByType<LumaLightBeam>();
            
            // Bir frame sonra Flying'e geç
            StartCoroutine(SafeInitialLaunch());
            
            if (_showDebugInfo)
                Debug.Log("[Spark] Reset completed at: " + position);
        }
                public void ResetForNewRun()
        {
            // State sıfırla
            _currentState = SparkState.Idle;
            
            // Physics sıfırla
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                _rb.bodyType = RigidbodyType2D.Dynamic;
            }
            
            // Hyper-Dash sıfırla
            _hasAirCharge = false;
            
            // Combo sıfırla
            _ricochetCombo = 0;
            _wallBounceCombo = 0;
            
            // Orbit sıfırla
            _currentPlanet = null;
            _currentOrbitAngle = 0f;
            _orbitEntryTimer = 0f;
            
            // Aim sıfırla
            _currentAimDirection = Vector2.zero;
            _currentAimPower = 0f;
            HideAimVisuals();
            
            // BUG FIX: Initial launch flag'i sıfırla
            _hasInitialLaunched = false;
            _isInputLocked = false;
            _inputLockTimer = 0f;
            
            // Visual sıfırla
            ResetVisualState();
            
            Debug.Log("[SparkController] Reset for new run completed");
        }


        /// <summary>
        /// Görsel durumu sıfırla
        /// </summary>
        private void ResetVisualState()
        {
            // Scale sıfırla
            if (_spriteTransform != null)
            {
                _spriteTransform.localScale = _originalScale;
            }
            
            // Rotation sıfırla
            transform.rotation = Quaternion.identity;
            
            // Trail temizle
            if (_trail != null)
            {
                _trail.Clear();
            }
            
            // Renk sıfırla
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _normalColor;
            }
        }

        #endregion
    }
}