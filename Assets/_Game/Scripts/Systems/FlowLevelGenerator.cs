// Assets/_Game/Scripts/Systems/FlowLevelGenerator.cs
using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    /// <summary>
    /// FLOW LEVEL GENERATOR - AKILLI, RİTMİK, STRATEJİK
    /// </summary>
    public class FlowLevelGenerator : MonoBehaviour
    {
        #region === SINGLETON ===
        
        public static FlowLevelGenerator Instance { get; private set; }
        
        #endregion

        #region === PREFABS ===
        
        [Header("=== GEZEGEN PREFABLARI ===")]
        [SerializeField] private GameObject _safePlanetPrefab;
        [SerializeField] private GameObject _bouncerPlanetPrefab;
        [SerializeField] private GameObject _voidPlanetPrefab;
        [SerializeField] private GameObject _rewardPlanetPrefab;
        [SerializeField] private GameObject _checkpointPlanetPrefab;
        
        #endregion

        #region === LANE SYSTEM ===
        
        [Header("=== ŞERİT SİSTEMİ ===")]
        [SerializeField] private float[] _lanes = { -2.5f, 0f, 2.5f };
        [SerializeField] private float _laneWidth = 2.5f;
        
        #endregion

        #region === SPAWN SETTINGS ===
        
        [Header("=== SPAWN AYARLARI ===")]
        [SerializeField] private float _verticalStep = 5f;
        [SerializeField] private float _verticalVariation = 0.5f;
        [SerializeField] private float _spawnAheadDistance = 40f;
        [SerializeField] private float _despawnDistance = 20f;
        [SerializeField] private float _safeZoneHeight = 50f;
        
        [Header("=== BAŞLANGIÇ AYARLARI ===")]
        [SerializeField] private Vector3 _startPlanetPosition = new Vector3(0, -3, 0);
        [SerializeField] private int _initialEasyPatternCount = 2;
        
        #endregion

        #region === PATTERN SYSTEM ===
        
        [Header("=== PATTERN SİSTEMİ ===")]
        [SerializeField] private List<SpawnPattern> _patterns = new List<SpawnPattern>();
        [SerializeField] private int _maxSamePatternRepeat = 2;
        
        #endregion

        #region === MILESTONE SYSTEM ===
        
        [Header("=== MİLESTONE SİSTEMİ ===")]
        [SerializeField] private float _milestoneInterval = 50f;
        [SerializeField] private int _milestoneReward = 50;
        
        #endregion

        #region === DIFFICULTY ===
        
        [Header("=== ZORLUK AYARLARI ===")]
        [SerializeField] private AnimationCurve _difficultyCurve;
        [SerializeField] private float _maxDifficultyHeight = 300f;
        
        #endregion

        #region === PRIVATE FIELDS ===
        
        private List<GameObject> _activePlanets = new List<GameObject>();
        private float _highestSpawnedY = 0f;
        private float _lastPlayerY = 0f;
        private Transform _player;
        private int _lastPatternIndex = -1;
        private int _samePatternCount = 0;
        private int _currentMilestone = 0;
        private float _currentDifficulty = 0f;
        
        private int _patternRowIndex = 0;
        private SpawnPattern _currentPattern;
        
        private bool _isInitialized = false;
        
        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            // Singleton Pattern
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[FlowGen] Duplicate instance destroyed!");
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Debug.Log("[FlowGen] Awake başladı...");
            
            // Player referansını bul
            FindPlayer();
            
            // Pattern ve difficulty curve'ü hazırla
            InitializePatterns();
            InitializeDifficultyCurve();
            
            // ÖNEMLİ: Gezegen spawn'ı GameState.Playing olana kadar YAPMA!
            _isInitialized = false;
            
            Debug.Log("[FlowGen] Awake tamamlandı - Playing bekliyor...");
        }

        private void Start()
        {
            // Event'e abone ol
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            
            // Eğer oyun zaten Playing ise (test için)
            if (GameManager.HasInstance && GameManager.Instance.IsPlaying)
            {
                InitializeLevel();
            }
        }

        private void OnDestroy()
        {
            // Singleton temizliği
            if (Instance == this)
            {
                Instance = null;
            }
            
            // Event temizliği
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void Update()
        {
            if (!_isInitialized || _player == null) return;
            
            // Sadece Playing state'inde çalış
            if (!GameManager.HasInstance || !GameManager.Instance.IsPlaying) return;

            float playerY = _player.position.y;
            
            // Yukarı çıkıyorsa spawn
            if (playerY > _lastPlayerY)
            {
                _lastPlayerY = playerY;
                UpdateDifficulty(playerY);
                
                while (_highestSpawnedY < playerY + _spawnAheadDistance)
                {
                    SpawnNextRow();
                }
                
                CleanupBehindPlanets(playerY);
                CheckMilestone(playerY);
            }
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing && !_isInitialized)
            {
                InitializeLevel();
            }
            else if (e.NewState == GameState.MainMenu)
            {
                CleanupAllPlanets();
                _isInitialized = false;
            }
        }

        #endregion

        #region === INITIALIZATION ===

        private void FindPlayer()
        {
            var spark = FindFirstObjectByType<SparkController>();
            if (spark != null)
            {
                _player = spark.transform;
                _lastPlayerY = _player.position.y;
                Debug.Log("[FlowGen] Player bulundu!");
            }
            else
            {
                Debug.LogWarning("[FlowGen] Player bulunamadı!");
            }
        }

        private void InitializePatterns()
        {
            if (_patterns.Count == 0)
            {
                CreateDefaultPatterns();
                Debug.Log($"[FlowGen] {_patterns.Count} varsayılan pattern oluşturuldu.");
            }
        }

        private void InitializeDifficultyCurve()
        {
            if (_difficultyCurve == null || _difficultyCurve.keys.Length == 0)
            {
                _difficultyCurve = new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(0.3f, 0.2f),
                    new Keyframe(0.6f, 0.5f),
                    new Keyframe(0.8f, 0.75f),
                    new Keyframe(1f, 1f)
                );
            }
        }

        /// <summary>
        /// Level'ı başlat - Sadece Playing state'inde çağrılır
        /// </summary>
        private void InitializeLevel()
        {
            if (_isInitialized) return;
            
            Debug.Log("[FlowGen] Initializing level...");
            
            // Player'ı yeniden bul
            FindPlayer();
            
            // Başlangıç gezegenini oluştur
            GameObject startPlanet = SpawnStartPlanet(_startPlanetPosition);
            if (startPlanet != null)
            {
                startPlanet.tag = "StartPlanet";
                Debug.Log($"[FlowGen] ✅ Start planet created: {startPlanet.transform.position}");
            }
            else
            {
                Debug.LogError("[FlowGen] ❌ Start planet oluşturulamadı!");
            }
            
            // İlk Y pozisyonunu ayarla
            _highestSpawnedY = 0f;
            _lastPlayerY = 0f;
            
            // Kolay patternlerle başla
            SpawnInitialEasyPatterns();
            
            _isInitialized = true;
            Debug.Log("[FlowGen] ✅ Level initialized!");
        }

        private GameObject SpawnStartPlanet(Vector3 position)
        {
            if (_safePlanetPrefab == null)
            {
                Debug.LogError("[FlowGen] Safe planet prefab atanmamış!");
                return null;
            }

            GameObject planet = Instantiate(_safePlanetPrefab, position, Quaternion.identity);
            planet.transform.SetParent(transform);
            planet.name = "Planet_Start";

            Planet planetComp = planet.GetComponent<Planet>();
            if (planetComp != null)
            {
                planetComp.SetPlanetType(PlanetType.Normal);
            }

            _activePlanets.Add(planet);
            return planet;
        }

        private void SpawnInitialEasyPatterns()
        {
            for (int i = 0; i < _initialEasyPatternCount; i++)
            {
                SpawnEasyPattern();
            }
            Debug.Log($"[FlowGen] {_initialEasyPatternCount} kolay pattern spawn edildi.");
        }

        private void SpawnEasyPattern()
        {
            SpawnPattern easyPattern = null;
            float lowestRisk = float.MaxValue;

            foreach (var pattern in _patterns)
            {
                if (pattern.risk < lowestRisk)
                {
                    lowestRisk = pattern.risk;
                    easyPattern = pattern;
                }
            }

            if (easyPattern != null)
            {
                _currentPattern = easyPattern;
                _patternRowIndex = 0;

                foreach (var row in easyPattern.rows)
                {
                    SpawnNextRow();
                }
            }
        }

        private void CreateDefaultPatterns()
        {
            // ZigZag - Kolay başlangıç
            _patterns.Add(new SpawnPattern
            {
                id = "zigzag_easy",
                patternType = PatternType.ZigZag,
                weight = 1.5f,
                risk = 0.1f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Safe }
                }
            });

            // Center Rush
            _patterns.Add(new SpawnPattern
            {
                id = "center_rush",
                patternType = PatternType.Straight,
                weight = 1.2f,
                risk = 0.15f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe }
                }
            });

            // Bouncer Introduction
            _patterns.Add(new SpawnPattern
            {
                id = "bouncer_intro",
                patternType = PatternType.BouncerSingle,
                weight = 1.0f,
                risk = 0.3f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Safe }
                }
            });

            // Cross Pattern
            _patterns.Add(new SpawnPattern
            {
                id = "cross_pattern",
                patternType = PatternType.Cross,
                weight = 0.9f,
                risk = 0.4f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe }
                }
            });

            // Bouncer Chain
            _patterns.Add(new SpawnPattern
            {
                id = "bouncer_chain",
                patternType = PatternType.BouncerChain,
                weight = 0.6f,
                risk = 0.7f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe }
                }
            });

            // The Wall
            _patterns.Add(new SpawnPattern
            {
                id = "the_wall",
                patternType = PatternType.Wall,
                weight = 0.4f,
                risk = 0.8f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Void },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Safe },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Safe }
                }
            });

            // Bouncer Heaven
            _patterns.Add(new SpawnPattern
            {
                id = "bouncer_heaven",
                patternType = PatternType.BouncerHeaven,
                weight = 0.3f,
                risk = 0.9f,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 1, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe }
                }
            });

            // Secret Path
            _patterns.Add(new SpawnPattern
            {
                id = "secret_path",
                patternType = PatternType.SecretPath,
                weight = 0.1f,
                risk = 0.6f,
                isSecret = true,
                rows = new List<PatternRow>
                {
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Reward },
                    new PatternRow { lane = 2, planetType = PlanetSpawnType.Bouncer },
                    new PatternRow { lane = 0, planetType = PlanetSpawnType.Safe }
                }
            });
        }

        #endregion

        #region === SPAWN SYSTEM ===

        private void SpawnNextRow()
        {
            if (_currentPattern == null || _patternRowIndex >= _currentPattern.rows.Count)
            {
                _currentPattern = SelectPattern();
                _patternRowIndex = 0;
            }

            PatternRow row = _currentPattern.rows[_patternRowIndex];
            
            float y = _highestSpawnedY + _verticalStep + Random.Range(-_verticalVariation, _verticalVariation);
            float x = GetLanePosition(row.lane);
            
            Vector3 spawnPos = new Vector3(x, y, 0);
            
            SpawnPlanet(spawnPos, row.planetType, _currentPattern.isSecret);
            
            _highestSpawnedY = y;
            _patternRowIndex++;
        }

        private SpawnPattern SelectPattern()
        {
            float height = _player != null ? _player.position.y : 0f;
            bool inSafeZone = height < _safeZoneHeight;
            
            List<SpawnPattern> validPatterns = new List<SpawnPattern>();
            float totalWeight = 0f;

            foreach (var pattern in _patterns)
            {
                if (inSafeZone && pattern.risk > 0.3f) continue;
                if (pattern.risk > _currentDifficulty + 0.3f) continue;
                
                if (_patterns.IndexOf(pattern) == _lastPatternIndex)
                {
                    if (_samePatternCount >= _maxSamePatternRepeat) continue;
                }
                
                validPatterns.Add(pattern);
                totalWeight += pattern.weight;
            }

            if (validPatterns.Count == 0)
            {
                return _patterns[0];
            }

            float random = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            foreach (var pattern in validPatterns)
            {
                cumulative += pattern.weight;
                if (random <= cumulative)
                {
                    int index = _patterns.IndexOf(pattern);
                    
                    if (index == _lastPatternIndex)
                        _samePatternCount++;
                    else
                        _samePatternCount = 0;
                    
                    _lastPatternIndex = index;
                    
                    if (pattern.risk > 0.5f)
                        Debug.Log($"[FlowGen] RİSKLİ PATTERN: {pattern.id}");
                    
                    return pattern;
                }
            }

            return validPatterns[0];
        }

        private float GetLanePosition(int lane)
        {
            lane = Mathf.Clamp(lane, 0, _lanes.Length - 1);
            return _lanes[lane];
        }

        private GameObject SpawnPlanet(Vector3 position, PlanetSpawnType spawnType, bool isSecret = false)
        {
            GameObject prefab = GetPrefabForType(spawnType);
            
            if (prefab == null)
            {
                Debug.LogWarning($"[FlowGen] Prefab bulunamadı: {spawnType}");
                return null;
            }

            GameObject planet = Instantiate(prefab, position, Quaternion.identity);
            planet.transform.SetParent(transform);
            planet.name = $"Planet_{spawnType}_{_activePlanets.Count}";
            
            Planet planetComp = planet.GetComponent<Planet>();
            if (planetComp != null)
            {
                PlanetType type = ConvertSpawnTypeToPlanetType(spawnType);
                planetComp.SetPlanetType(type);
            }

            if (isSecret)
            {
                SpriteRenderer sr = planet.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = new Color(1f, 0.8f, 0f, 0.9f);
                }
            }

            _activePlanets.Add(planet);
            return planet;
        }

        private GameObject GetPrefabForType(PlanetSpawnType type)
        {
            return type switch
            {
                PlanetSpawnType.Safe => _safePlanetPrefab,
                PlanetSpawnType.Bouncer => _bouncerPlanetPrefab,
                PlanetSpawnType.Void => _voidPlanetPrefab,
                PlanetSpawnType.Reward => _rewardPlanetPrefab ?? _safePlanetPrefab,
                PlanetSpawnType.Checkpoint => _checkpointPlanetPrefab ?? _safePlanetPrefab,
                _ => _safePlanetPrefab
            };
        }

        private PlanetType ConvertSpawnTypeToPlanetType(PlanetSpawnType spawnType)
        {
            return spawnType switch
            {
                PlanetSpawnType.Safe => PlanetType.Normal,
                PlanetSpawnType.Bouncer => PlanetType.Bouncer,
                PlanetSpawnType.Void => PlanetType.Void,
                PlanetSpawnType.Reward => PlanetType.Normal,
                PlanetSpawnType.Checkpoint => PlanetType.Normal,
                _ => PlanetType.Normal
            };
        }

        #endregion

        #region === DIFFICULTY SYSTEM ===

        private void UpdateDifficulty(float playerY)
        {
            float t = Mathf.Clamp01(playerY / _maxDifficultyHeight);
            _currentDifficulty = _difficultyCurve.Evaluate(t);
        }

        #endregion

        #region === MILESTONE SYSTEM ===

        private void CheckMilestone(float playerY)
        {
            int milestoneIndex = Mathf.FloorToInt(playerY / _milestoneInterval);
            
            if (milestoneIndex > _currentMilestone)
            {
                _currentMilestone = milestoneIndex;
                TriggerMilestone(milestoneIndex);
            }
        }

        private void TriggerMilestone(int index)
        {
            int reward = Mathf.RoundToInt(_milestoneReward * (1f + index * 0.2f));
            Debug.Log($"[FlowGen] 🎉 MILESTONE {index}! Ödül: {reward} StarDust");
            
            if (index % 2 == 0)
            {
                _currentPattern = _patterns.Find(p => p.id == "bouncer_heaven");
                _patternRowIndex = 0;
            }
        }

        #endregion

        #region === CLEANUP ===

        private void CleanupBehindPlanets(float playerY)
        {
            float despawnY = playerY - _despawnDistance;

            for (int i = _activePlanets.Count - 1; i >= 0; i--)
            {
                if (_activePlanets[i] == null)
                {
                    _activePlanets.RemoveAt(i);
                    continue;
                }

                if (_activePlanets[i].transform.position.y < despawnY)
                {
                    Destroy(_activePlanets[i]);
                    _activePlanets.RemoveAt(i);
                }
            }
        }

        private void CleanupAllPlanets()
        {
            foreach (var planet in _activePlanets)
            {
                if (planet != null)
                {
                    Destroy(planet);
                }
            }
            _activePlanets.Clear();
            
            _highestSpawnedY = 0f;
            _lastPlayerY = 0f;
            _currentMilestone = 0;
            _currentDifficulty = 0f;
            _patternRowIndex = 0;
            _currentPattern = null;
            _lastPatternIndex = -1;
            _samePatternCount = 0;
            
            Debug.Log("[FlowGen] All planets cleaned up");
        }

        #endregion

        #region === PUBLIC API ===

        public void ForceSpawnPattern(string patternId)
        {
            var pattern = _patterns.Find(p => p.id == patternId);
            if (pattern != null)
            {
                _currentPattern = pattern;
                _patternRowIndex = 0;
                Debug.Log($"[FlowGen] Pattern zorlandı: {patternId}");
            }
        }

        public void SetPlayer(Transform player)
        {
            _player = player;
            _lastPlayerY = player.position.y;
        }

        public void ResetGenerator()
        {
            CleanupAllPlanets();
            _isInitialized = false;
            InitializeLevel();
        }

        public float CurrentDifficulty => _currentDifficulty;
        public int CurrentMilestone => _currentMilestone;
        public bool IsInitialized => _isInitialized;
        public float HighestSpawnedY => _highestSpawnedY;
        public int ActivePlanetCount => _activePlanets.Count;

        #endregion

        #region === DEBUG ===

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
            foreach (float lane in _lanes)
            {
                Vector3 start = new Vector3(lane, -10, 0);
                Vector3 end = new Vector3(lane, 500, 0);
                Gizmos.DrawLine(start, end);
            }

            Gizmos.color = new Color(0f, 1f, 0f, 0.1f);
            Gizmos.DrawCube(new Vector3(0, _safeZoneHeight / 2, 0), new Vector3(10, _safeZoneHeight, 1));
            
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_startPlanetPosition, 1f);
        }

        #endregion
    }

    #region === DATA CLASSES ===

    [System.Serializable]
    public class SpawnPattern
    {
        public string id;
        public PatternType patternType;
        public float weight = 1f;
        public float risk = 0.5f;
        public bool isSecret = false;
        public bool isMilestone = false;
        public List<PatternRow> rows = new List<PatternRow>();
    }

    [System.Serializable]
    public class PatternRow
    {
        public int lane = 1;
        public PlanetSpawnType planetType = PlanetSpawnType.Safe;
    }

    public enum PatternType
    {
        ZigZag,
        Straight,
        Cross,
        BouncerSingle,
        BouncerChain,
        BouncerHeaven,
        Wall,
        SecretPath,
        Milestone
    }

    public enum PlanetSpawnType
    {
        Safe,
        Bouncer,
        Void,
        Reward,
        Checkpoint
    }

    #endregion
}