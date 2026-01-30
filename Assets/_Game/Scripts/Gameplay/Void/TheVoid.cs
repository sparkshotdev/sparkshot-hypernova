// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Gameplay/Void/TheVoid.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0 (Temizlenmiş - UI kodları kaldırıldı)
// AÇIKLAMA: Oyuncuyu takip eden tehlike sistemi
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Gameplay
{
    /// <summary>
    /// THE VOID - Oyuncuyu takip eden karanlık tehlike
    /// 
    /// Davranış:
    /// → Oyuncu yükseldikçe takip eder
    /// → Oyuncu çok uzaklaşırsa hızlanır
    /// → Oyuncu yakınlaşırsa yavaşlar
    /// → Oyuncuya değerse öldürür
    /// → Zorluk seviyesine göre hız ayarlanır
    /// </summary>
    public class TheVoid : MonoBehaviour
    {
        #region === HAREKET AYARLARI ===

        [Header("=== HAREKET ===")]
        [SerializeField] private float _baseRiseSpeed = 0.3f;
        [SerializeField] private float _maxRiseSpeed = 2f;
        [SerializeField] private float _accelerationRate = 0.02f;
        [SerializeField] private float _catchUpMultiplier = 1.5f;

        [Header("=== MESAFE ===")]
        [SerializeField] private float _minDistanceFromSpark = 8f;
        [SerializeField] private float _killDistance = 1f;
        [SerializeField] private float _startDelay = 2f;

        [Header("=== UYARI ===")]
        [SerializeField] private float _warningDistance = 5f;
        [SerializeField] private float _dangerDistance = 3f;

        [Header("=== ZORLUK ===")]
        [SerializeField] private float _difficultySpeedMultiplier = 1f;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showDebugLogs = false;
        [SerializeField] private float _currentSpeed;
        [SerializeField] private float _distanceToSpark;

        #endregion

        #region === PRIVATE FIELDS ===

        private Transform _spark;
        private SparkController _sparkController;
        private bool _isActive = false;
        private float _startTimer;
        private float _proximityNormalized;

        #endregion

        #region === PROPERTIES ===

        public float DistanceToSpark => _distanceToSpark;
        public float CurrentSpeed => _currentSpeed;
        public bool IsActive => _isActive;
        public float ProximityNormalized => _proximityNormalized;

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Start()
        {
            Initialize();
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void Update()
        {
            if (!CanUpdate()) return;

            if (_startTimer > 0)
            {
                _startTimer -= Time.deltaTime;
                return;
            }

            _isActive = true;
            UpdateMovement();
            UpdateProximity();
            CheckKill();
        }

        #endregion

        #region === INITIALIZATION ===

        private void Initialize()
        {
            _currentSpeed = _baseRiseSpeed;
            _startTimer = _startDelay;

            // Spark'ı bul
            _sparkController = FindFirstObjectByType<SparkController>();
            if (_sparkController != null)
            {
                _spark = _sparkController.transform;
            }
            else
            {
                Debug.LogWarning("[TheVoid] SparkController bulunamadı!");
            }

            // Zorluk çarpanını yükle
            LoadDifficultyMultiplier();

            Log("Initialized");
        }

        private void LoadDifficultyMultiplier()
        {
            // PlayerPrefs'ten zorluk seviyesini oku
            int difficulty = PlayerPrefs.GetInt("SelectedDifficulty", 1);
            
            _difficultySpeedMultiplier = difficulty switch
            {
                0 => 0.6f,  // Easy
                1 => 1.0f,  // Normal
                2 => 1.4f,  // Hard
                3 => 1.8f,  // Expert
                4 => 2.5f,  // Nightmare
                _ => 1.0f
            };

            Log($"Difficulty multiplier: {_difficultySpeedMultiplier}");
        }

        #endregion

        #region === EVENT SUBSCRIPTIONS ===

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        #endregion

        #region === UPDATE LOGIC ===

        private bool CanUpdate()
        {
            if (_spark == null) return false;
            if (!GameManager.HasInstance) return false;
            if (!GameManager.Instance.IsPlaying) return false;
            return true;
        }

        private void UpdateMovement()
        {
            if (!_isActive) return;

            float sparkY = _spark.position.y;
            float voidY = transform.position.y;
            _distanceToSpark = sparkY - voidY;

            // Hedef hız hesaplama
            float targetSpeed;

            if (_distanceToSpark > _minDistanceFromSpark * 2f)
            {
                // Oyuncu çok uzakta - hızlan
                targetSpeed = _maxRiseSpeed * _difficultySpeedMultiplier;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed,
                    _accelerationRate * _catchUpMultiplier * Time.deltaTime);
            }
            else if (_distanceToSpark < _minDistanceFromSpark)
            {
                // Oyuncu yakında - yavaşla
                targetSpeed = _baseRiseSpeed * 0.3f * _difficultySpeedMultiplier;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed,
                    _accelerationRate * 2f * Time.deltaTime);
            }
            else
            {
                // Normal mesafe - normal hız
                targetSpeed = _baseRiseSpeed * _difficultySpeedMultiplier;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed,
                    _accelerationRate * Time.deltaTime);
            }

            // Hareket
            transform.Translate(Vector3.up * _currentSpeed * Time.deltaTime);
        }

        private void UpdateProximity()
        {
            // Proximity hesapla (0 = güvenli, 1 = tehlike)
            if (_distanceToSpark <= _dangerDistance)
            {
                _proximityNormalized = 1f;
            }
            else if (_distanceToSpark >= _warningDistance)
            {
                _proximityNormalized = 0f;
            }
            else
            {
                _proximityNormalized = 1f - ((_distanceToSpark - _dangerDistance) / (_warningDistance - _dangerDistance));
            }

            // UI'a bildir
            if (_proximityNormalized > 0.1f)
            {
                EventBus.Publish(new VoidApproachingEvent(_proximityNormalized));
            }
        }

        private void CheckKill()
        {
            if (_distanceToSpark < _killDistance)
            {
                if (_sparkController != null && _sparkController.CurrentState != SparkState.Dead)
                {
                    Log("🌑 Oyuncuyu yakaladı!");
                    _sparkController.Die("Void");
                    _isActive = false;
                }
            }
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            switch (e.NewState)
            {
                case GameState.Playing:
                    _startTimer = _startDelay;
                    LoadDifficultyMultiplier();
                    Log("Game started - Void awakening...");
                    break;

                case GameState.Paused:
                    // Pause'da bir şey yapma, Time.timeScale zaten 0
                    break;

                case GameState.GameOver:
                case GameState.MainMenu:
                    _isActive = false;
                    break;
            }
        }

        #endregion

        #region === PUBLIC API ===

        /// <summary>
        /// Void'u belirli pozisyona resetle
        /// </summary>
        public void ResetPosition(float yPosition)
        {
            transform.position = new Vector3(0, yPosition, 0);
            _currentSpeed = _baseRiseSpeed;
            _startTimer = _startDelay;
            _isActive = false;
            _proximityNormalized = 0f;

            Log($"Reset to Y: {yPosition}");
        }

        /// <summary>
        /// Void'u oyuncunun altına resetle
        /// </summary>
        public void ResetBelowPlayer(float offset = 15f)
        {
            if (_spark != null)
            {
                float newY = _spark.position.y - offset;
                ResetPosition(newY);
            }
        }

        /// <summary>
        /// Spark referansını güncelle
        /// </summary>
        public void SetSparkReference(Transform spark)
        {
            _spark = spark;
            if (spark != null)
            {
                _sparkController = spark.GetComponent<SparkController>();
            }
        }

        /// <summary>
        /// Hız çarpanını ayarla (zorluk için)
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            _difficultySpeedMultiplier = Mathf.Clamp(multiplier, 0.3f, 3f);
            Log($"Speed multiplier set to: {_difficultySpeedMultiplier}");
        }

        /// <summary>
        /// Anlık hızlandırma (power-up vb. için)
        /// </summary>
        public void ApplySpeedBoost(float boostAmount, float duration)
        {
            StartCoroutine(SpeedBoostCoroutine(boostAmount, duration));
        }

        private System.Collections.IEnumerator SpeedBoostCoroutine(float boost, float duration)
        {
            float originalMultiplier = _difficultySpeedMultiplier;
            _difficultySpeedMultiplier *= boost;

            yield return new WaitForSeconds(duration);

            _difficultySpeedMultiplier = originalMultiplier;
        }

        /// <summary>
        /// Oyuncuya olan mesafeyi döndür
        /// </summary>
        public float GetDistanceToSpark()
        {
            return _distanceToSpark;
        }

        /// <summary>
        /// Tehlike seviyesini döndür (0-1)
        /// </summary>
        public float GetDangerLevel()
        {
            return _proximityNormalized;
        }

        #endregion

        #region === DEBUG ===

        private void Log(string message)
        {
            if (_showDebugLogs)
            {
                Debug.Log($"[TheVoid] {message}");
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Kill zone
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * _killDistance, 0.5f);

            // Danger zone
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * _dangerDistance, 
                new Vector3(10f, 0.2f, 1f));

            // Warning zone
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * _warningDistance, 
                new Vector3(10f, 0.2f, 1f));

            // Min distance
            Gizmos.color = new Color(0f, 1f, 0f, 0.2f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * _minDistanceFromSpark, 
                new Vector3(10f, 0.2f, 1f));
        }

        #endregion


                #region === RESTART SUPPORT ===

        /// <summary>
        /// Void'u başlangıç pozisyonuna döndürür
        /// </summary>
        public void ResetToStart(float yPosition = -15f)
        {
            transform.position = new Vector3(
                transform.position.x,
                yPosition,
                transform.position.z
            );
            
            // Hız sıfırla (mevcut değişken adı: _currentSpeed)
            _currentSpeed = _baseRiseSpeed;
            
            // State sıfırla (mevcut değişken adı: _startTimer)
            _isActive = false;
            _startTimer = _startDelay;
            _proximityNormalized = 0f;
            
            Debug.Log($"[TheVoid] Reset to Y: {yPosition}");
        }

        /// <summary>
        /// Void'u aktifleştir
        /// </summary>
        public void Activate()
        {
            _isActive = true;
            Debug.Log("[TheVoid] Activated");
        }

        #endregion
    }
}