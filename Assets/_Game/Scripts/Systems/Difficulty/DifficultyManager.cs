// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Difficulty/DifficultyManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0 (FNF Tarzı)
// AÇIKLAMA: Zorluk yönetimi - Tüm sistemlere ayarları dağıtır
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Systems.Difficulty
{
    /// <summary>
    /// Zorluk değiştiğinde yayınlanır
    /// </summary>
    public class DifficultyChangedEvent : GameEvent
    {
        public DifficultyLevel PreviousLevel { get; private set; }
        public DifficultyLevel NewLevel { get; private set; }
        public DifficultySettings Settings { get; private set; }

        public DifficultyChangedEvent(DifficultyLevel previous, DifficultyLevel newLevel, DifficultySettings settings)
        {
            PreviousLevel = previous;
            NewLevel = newLevel;
            Settings = settings;
        }
    }

    /// <summary>
    /// DIFFICULTY MANAGER - FNF Tarzı Zorluk Sistemi
    /// 
    /// Sorumluluklar:
    /// → Zorluk seçimi ve değiştirme
    /// → Aktif ayarları diğer sistemlere sağlama
    /// → Zorluk bazlı istatistik kaydetme
    /// → Kilit açılmış zorlukları takip etme
    /// </summary>
    public class DifficultyManager : Singleton<DifficultyManager>
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== ZORLUK SEVİYELERİ ===")]
        [SerializeField] private List<DifficultySettings> _difficulties = new List<DifficultySettings>();

        [Header("=== AKTİF SEVİYE ===")]
        [SerializeField] private DifficultyLevel _currentLevel = DifficultyLevel.Normal;
        [SerializeField] private DifficultySettings _activeSettings;

        [Header("=== KİLİT SİSTEMİ ===")]
        [SerializeField] private bool _expertUnlocked = false;
        [SerializeField] private bool _nightmareUnlocked = false;
        [SerializeField] private int _requiredWinsForExpert = 5;
        [SerializeField] private int _requiredWinsForNightmare = 10;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _enableDebugLogs = true;

        #endregion

        #region === PRIVATE FIELDS ===

        private Dictionary<DifficultyLevel, int> _winsPerDifficulty = new Dictionary<DifficultyLevel, int>();
        private Dictionary<DifficultyLevel, int> _highScoresPerDifficulty = new Dictionary<DifficultyLevel, int>();
        private bool _isInitialized = false;

        private const string WINS_KEY_PREFIX = "DifficultyWins_";
        private const string HIGHSCORE_KEY_PREFIX = "DifficultyHighScore_";
        private const string LAST_DIFFICULTY_KEY = "LastPlayedDifficulty";

        #endregion

        #region === PROPERTIES ===

        public DifficultyLevel CurrentLevel => _currentLevel;
        public DifficultySettings ActiveSettings => _activeSettings;
        public bool IsInitialized => _isInitialized;

        // Aktif ayarlardan hızlı erişim
        public float VoidSpeedMultiplier => _activeSettings?.VoidSpeedMultiplier ?? 1f;
        public float ScoreMultiplier => _activeSettings?.ScoreMultiplier ?? 1f;
        public float LootMultiplier => _activeSettings?.LootMultiplier ?? 1f;
        public float PlanetGapMultiplier => _activeSettings?.PlanetGapMultiplier ?? 1f;
        public float TrapPlanetChance => _activeSettings?.TrapPlanetChance ?? 0.1f;
        public float PerfectLaunchWindow => _activeSettings?.PerfectLaunchWindow ?? 0.15f;

        // Kilit durumları
        public bool IsExpertUnlocked => _expertUnlocked;
        public bool IsNightmareUnlocked => _nightmareUnlocked;

        // Toplam zoruluk sayısı (kilitli olanlar dahil)
        public int TotalDifficultyCount => _difficulties.Count;
        
        // Açık zorluk sayısı
        public int UnlockedDifficultyCount
        {
            get
            {
                int count = 3; // Easy, Normal, Hard her zaman açık
                if (_expertUnlocked) count++;
                if (_nightmareUnlocked) count++;
                return Mathf.Min(count, _difficulties.Count);
            }
        }

        #endregion

        #region === INITIALIZATION ===

        protected override void OnSingletonAwake()
        {
            InitializeDefaultDifficulties();
            LoadData();
            
            // Son oynanan zorluğu yükle
            int lastDiff = PlayerPrefs.GetInt(LAST_DIFFICULTY_KEY, 1);
            SetDifficulty((DifficultyLevel)Mathf.Clamp(lastDiff, 0, UnlockedDifficultyCount - 1));
            
            _isInitialized = true;
            Log($"Initialized - Current: {_currentLevel}, Unlocked: {UnlockedDifficultyCount}");
        }

        private void InitializeDefaultDifficulties()
        {
            if (_difficulties.Count > 0) return;

            _difficulties.Clear();
            _difficulties.Add(DifficultySettings.CreateDefault(DifficultyLevel.Easy));
            _difficulties.Add(DifficultySettings.CreateDefault(DifficultyLevel.Normal));
            _difficulties.Add(DifficultySettings.CreateDefault(DifficultyLevel.Hard));
            _difficulties.Add(DifficultySettings.CreateDefault(DifficultyLevel.Expert));
            _difficulties.Add(DifficultySettings.CreateDefault(DifficultyLevel.Nightmare));

            Log($"Created {_difficulties.Count} default difficulty levels");
        }

        #endregion

        #region === DIFFICULTY SELECTION (FNF STYLE) ===

        /// <summary>
        /// Zorluğu bir adım artır (sağ ok)
        /// </summary>
        public bool IncreaseDifficulty()
        {
            int currentIndex = (int)_currentLevel;
            int maxIndex = UnlockedDifficultyCount - 1;

            if (currentIndex >= maxIndex)
            {
                Log("Already at max difficulty");
                return false;
            }

            SetDifficulty((DifficultyLevel)(currentIndex + 1));
            return true;
        }

        /// <summary>
        /// Zorluğu bir adım azalt (sol ok)
        /// </summary>
        public bool DecreaseDifficulty()
        {
            int currentIndex = (int)_currentLevel;

            if (currentIndex <= 0)
            {
                Log("Already at min difficulty");
                return false;
            }

            SetDifficulty((DifficultyLevel)(currentIndex - 1));
            return true;
        }

        /// <summary>
        /// Belirli bir zorluğu seç
        /// </summary>
        public bool SetDifficulty(DifficultyLevel level)
        {
            // Kilit kontrolü
            if (!IsDifficultyUnlocked(level))
            {
                Log($"Difficulty {level} is locked!");
                return false;
            }

            // Index kontrolü
            int index = (int)level;
            if (index < 0 || index >= _difficulties.Count)
            {
                Log($"Invalid difficulty index: {index}");
                return false;
            }

            DifficultyLevel previousLevel = _currentLevel;
            _currentLevel = level;
            _activeSettings = _difficulties[index];

            // Kaydet
            PlayerPrefs.SetInt(LAST_DIFFICULTY_KEY, index);
            PlayerPrefs.Save();

            // Event yayınla
            EventBus.Publish(new DifficultyChangedEvent(previousLevel, level, _activeSettings));

            Log($"Difficulty changed: {previousLevel} -> {level}");
            return true;
        }

        /// <summary>
        /// Zorluk açık mı kontrol et
        /// </summary>
        public bool IsDifficultyUnlocked(DifficultyLevel level)
        {
            return level switch
            {
                DifficultyLevel.Easy => true,
                DifficultyLevel.Normal => true,
                DifficultyLevel.Hard => true,
                DifficultyLevel.Expert => _expertUnlocked,
                DifficultyLevel.Nightmare => _nightmareUnlocked,
                _ => false
            };
        }

        /// <summary>
        /// Belirli indexdeki zorluğu al
        /// </summary>
        public DifficultySettings GetDifficultyByIndex(int index)
        {
            if (index < 0 || index >= _difficulties.Count)
                return null;
            return _difficulties[index];
        }

        /// <summary>
        /// Tüm açık zorlukları listele
        /// </summary>
        public List<DifficultySettings> GetUnlockedDifficulties()
        {
            List<DifficultySettings> result = new List<DifficultySettings>();
            
            for (int i = 0; i < _difficulties.Count; i++)
            {
                if (IsDifficultyUnlocked((DifficultyLevel)i))
                {
                    result.Add(_difficulties[i]);
                }
            }

            return result;
        }

        #endregion

        #region === WIN TRACKING & UNLOCKS ===

        /// <summary>
        /// Oyun kazanıldığında çağır
        /// </summary>
        public void RecordWin(int score)
        {
            // Kazanma sayısını artır
            if (!_winsPerDifficulty.ContainsKey(_currentLevel))
                _winsPerDifficulty[_currentLevel] = 0;
            
            _winsPerDifficulty[_currentLevel]++;

            // High score güncelle
            if (!_highScoresPerDifficulty.ContainsKey(_currentLevel))
                _highScoresPerDifficulty[_currentLevel] = 0;

            if (score > _highScoresPerDifficulty[_currentLevel])
            {
                _highScoresPerDifficulty[_currentLevel] = score;
            }

            // Kilit açma kontrolü
            CheckUnlocks();

            // Kaydet
            SaveData();

            Log($"Win recorded on {_currentLevel}. Total wins: {_winsPerDifficulty[_currentLevel]}, Score: {score}");
        }

        private void CheckUnlocks()
        {
            // Expert kilit açma (Hard'da belirli sayıda kazanma)
            if (!_expertUnlocked)
            {
                int hardWins = _winsPerDifficulty.GetValueOrDefault(DifficultyLevel.Hard, 0);
                if (hardWins >= _requiredWinsForExpert)
                {
                    _expertUnlocked = true;
                    Log("Expert difficulty UNLOCKED!");
                    // TODO: Event yayınla
                }
            }

            // Nightmare kilit açma (Expert'te belirli sayıda kazanma)
            if (!_nightmareUnlocked && _expertUnlocked)
            {
                int expertWins = _winsPerDifficulty.GetValueOrDefault(DifficultyLevel.Expert, 0);
                if (expertWins >= _requiredWinsForNightmare)
                {
                    _nightmareUnlocked = true;
                    Log("Nightmare difficulty UNLOCKED!");
                    // TODO: Event yayınla
                }
            }
        }

        /// <summary>
        /// Belirli zorlukta kaç kez kazanıldı
        /// </summary>
        public int GetWinCount(DifficultyLevel level)
        {
            return _winsPerDifficulty.GetValueOrDefault(level, 0);
        }

        /// <summary>
        /// Belirli zorlukta en yüksek skor
        /// </summary>
        public int GetHighScore(DifficultyLevel level)
        {
            return _highScoresPerDifficulty.GetValueOrDefault(level, 0);
        }

        #endregion

        #region === SAVE / LOAD ===

        private void SaveData()
        {
            // Kazanma sayıları
            foreach (var kvp in _winsPerDifficulty)
            {
                PlayerPrefs.SetInt(WINS_KEY_PREFIX + kvp.Key.ToString(), kvp.Value);
            }

            // High scores
            foreach (var kvp in _highScoresPerDifficulty)
            {
                PlayerPrefs.SetInt(HIGHSCORE_KEY_PREFIX + kvp.Key.ToString(), kvp.Value);
            }

            // Kilit durumları
            PlayerPrefs.SetInt("ExpertUnlocked", _expertUnlocked ? 1 : 0);
            PlayerPrefs.SetInt("NightmareUnlocked", _nightmareUnlocked ? 1 : 0);

            PlayerPrefs.Save();
        }

        private void LoadData()
        {
            // Kazanma sayıları
            foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
            {
                int wins = PlayerPrefs.GetInt(WINS_KEY_PREFIX + level.ToString(), 0);
                if (wins > 0)
                    _winsPerDifficulty[level] = wins;

                int highScore = PlayerPrefs.GetInt(HIGHSCORE_KEY_PREFIX + level.ToString(), 0);
                if (highScore > 0)
                    _highScoresPerDifficulty[level] = highScore;
            }

            // Kilit durumları
            _expertUnlocked = PlayerPrefs.GetInt("ExpertUnlocked", 0) == 1;
            _nightmareUnlocked = PlayerPrefs.GetInt("NightmareUnlocked", 0) == 1;
        }

        [ContextMenu("🗑️ Clear All Difficulty Data")]
        public void ClearAllData()
        {
            _winsPerDifficulty.Clear();
            _highScoresPerDifficulty.Clear();
            _expertUnlocked = false;
            _nightmareUnlocked = false;

            foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
            {
                PlayerPrefs.DeleteKey(WINS_KEY_PREFIX + level.ToString());
                PlayerPrefs.DeleteKey(HIGHSCORE_KEY_PREFIX + level.ToString());
            }

            PlayerPrefs.DeleteKey("ExpertUnlocked");
            PlayerPrefs.DeleteKey("NightmareUnlocked");
            PlayerPrefs.Save();

            SetDifficulty(DifficultyLevel.Normal);
            Log("All difficulty data cleared!");
        }

        #endregion

        #region === DEBUG ===

        private void Log(string message)
        {
            if (_enableDebugLogs)
                Debug.Log($"[DifficultyManager] {message}");
        }

        [ContextMenu("🔓 Unlock All Difficulties")]
        private void DebugUnlockAll()
        {
            _expertUnlocked = true;
            _nightmareUnlocked = true;
            SaveData();
            Log("All difficulties unlocked!");
        }

        [ContextMenu("📋 Log Status")]
        private void DebugLogStatus()
        {
            Debug.Log($"=== DIFFICULTY STATUS ===");
            Debug.Log($"Current: {_currentLevel}");
            Debug.Log($"Unlocked: {UnlockedDifficultyCount}/{TotalDifficultyCount}");
            Debug.Log($"Expert: {(_expertUnlocked ? "Unlocked" : "Locked")}");
            Debug.Log($"Nightmare: {(_nightmareUnlocked ? "Unlocked" : "Locked")}");
            
            foreach (DifficultyLevel level in Enum.GetValues(typeof(DifficultyLevel)))
            {
                Debug.Log($"  {level}: Wins={GetWinCount(level)}, HighScore={GetHighScore(level)}");
            }
        }

        #endregion
    }
}