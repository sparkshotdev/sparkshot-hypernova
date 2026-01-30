// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Odyssey/OdysseyManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0 (AAA Kalite)
// AÇIKLAMA: Hikaye modu yöneticisi - Galaksiler, Levellar, İlerleme
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using SparkShot.Core;
using SparkShot.Systems.Nexus;
using SparkShot.Systems.SparksRoom;

namespace SparkShot.Systems.Odyssey
{
    /// <summary>
    /// ODYSSEY MANAGER - Hikaye Modu Yöneticisi
    /// 
    /// Sorumluluklar:
    /// → Galaksi ve level yönetimi
    /// → İlerleme takibi ve kaydetme
    /// → Yıldız sistemi
    /// → Level tamamlama ve ödül dağıtımı
    /// → Kilit açma mantığı
    /// → Hikaye/Diyalog tetikleme
    /// 
    /// Akış:
    /// 1. Oyuncu galaksi seçer
    /// 2. Level seçer
    /// 3. Level başlar (modifiyeler uygulanır)
    /// 4. Oyuncu oynar
    /// 5. Level biter → Yıldız hesaplanır → Ödüller verilir
    /// 6. Sonraki level açılır
    /// </summary>
    public class OdysseyManager : Singleton<OdysseyManager>
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== VERİ TABANI ===")]
        [SerializeField] private OdysseyDatabase _database;

        [Header("=== RUNTIME GALAKSİLER ===")]
        [SerializeField] private List<OdysseyGalaxyData> _galaxies = new List<OdysseyGalaxyData>();

        [Header("=== AKTİF OTURUM ===")]
        [SerializeField] private string _currentGalaxyID;
        [SerializeField] private string _currentLevelID;
        [SerializeField] private bool _isInOdysseyLevel;

        [Header("=== İSTATİSTİKLER ===")]
        [SerializeField] private int _totalStarsEarned;
        [SerializeField] private int _totalLevelsCompleted;

        [Header("=== AYARLAR ===")]
        [SerializeField] private bool _enableDebugLogs = true;
        [SerializeField] private bool _autoUnlockNextLevel = true;
        [SerializeField] private bool _autoSaveProgress = true;

        #endregion

        #region === PRIVATE FIELDS ===

        private OdysseyGalaxyData _currentGalaxy;
        private OdysseyLevelData _currentLevel;
        private bool _isInitialized;

        // Session verileri (aktif oyun için)
        private float _sessionStartTime;
        private int _sessionHeight;
        private int _sessionMaxCombo;
        private int _sessionCollectibles;
        private int _sessionLaunches;

        // Save key
        private const string SAVE_KEY = "OdysseySaveData_v2";

        #endregion

        #region === PROPERTIES ===

        public IReadOnlyList<OdysseyGalaxyData> Galaxies => _galaxies;
        public OdysseyGalaxyData CurrentGalaxy => _currentGalaxy;
        public OdysseyLevelData CurrentLevel => _currentLevel;
        public bool IsInOdysseyLevel => _isInOdysseyLevel;
        public bool IsInitialized => _isInitialized;

        public int TotalStarsEarned => _totalStarsEarned;
        public int TotalLevelsCompleted => _totalLevelsCompleted;
        public int TotalLevels => _galaxies.Sum(g => g.LevelCount);
        public int UnlockedGalaxyCount => _galaxies.Count(g => !g.IsLocked);

        public float OverallProgress => TotalLevels > 0 
            ? (float)_totalLevelsCompleted / TotalLevels * 100f 
            : 0f;

        #endregion

        #region === INITIALIZATION ===

        protected override void OnSingletonAwake()
        {
            InitializeGalaxies();
            LoadProgress();
            SubscribeToEvents();
            _isInitialized = true;

            Log($"Initialized - {_galaxies.Count} galaxies, {_totalStarsEarned} total stars");
        }

        protected override void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_autoSaveProgress)
            {
                SaveProgress();
            }
            base.OnDestroy();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _autoSaveProgress)
            {
                SaveProgress();
            }
        }

        private void InitializeGalaxies()
        {
            _galaxies.Clear();

            if (_database != null && _database.Galaxies.Count > 0)
            {
                // Database'den yükle
                foreach (var galaxyTemplate in _database.Galaxies)
                {
                    // Deep copy oluştur
                    var galaxy = CloneGalaxy(galaxyTemplate);
                    _galaxies.Add(galaxy);
                }
            }
            else
            {
                // Default galaksiler oluştur
                CreateDefaultGalaxies();
            }

            // İlk galaksi her zaman açık
            if (_galaxies.Count > 0)
            {
                _galaxies[0].Status = OdysseyGalaxyStatus.Unlocked;
                if (_galaxies[0].Levels.Count > 0)
                {
                    _galaxies[0].Levels[0].Status = OdysseyLevelStatus.Unlocked;
                }
            }
        }

        private OdysseyGalaxyData CloneGalaxy(OdysseyGalaxyData template)
        {
            var galaxy = new OdysseyGalaxyData
            {
                ID = template.ID,
                DisplayName = template.DisplayName,
                Description = template.Description,
                GalaxyIndex = template.GalaxyIndex,
                Icon = template.Icon,
                Background = template.Background,
                PrimaryColor = template.PrimaryColor,
                SecondaryColor = template.SecondaryColor,
                BackgroundGradientStart = template.BackgroundGradientStart,
                BackgroundGradientEnd = template.BackgroundGradientEnd,
                ThemeMusicID = template.ThemeMusicID,
                RequiredStarsToUnlock = template.RequiredStarsToUnlock,
                RequiredGalaxyID = template.RequiredGalaxyID,
                CompletionRewardID = template.CompletionRewardID,
                CompletionBonusStarDust = template.CompletionBonusStarDust,
                CompletionBonusTokens = template.CompletionBonusTokens,
                HasIntroStory = template.HasIntroStory,
                HasOutroStory = template.HasOutroStory,
                StoryChapterID = template.StoryChapterID,
                Status = template.Status
            };

            // Levelleri kopyala
            foreach (var levelTemplate in template.Levels)
            {
                galaxy.Levels.Add(levelTemplate.Clone());
            }

            return galaxy;
        }

        private void CreateDefaultGalaxies()
        {
            // Basit default galaksiler
            var galaxy1 = new OdysseyGalaxyData("galaxy_nova", "Nova Cradle", 0,
                new Color(0.2f, 0.6f, 1f), new Color(0.4f, 0.8f, 1f));
            galaxy1.Description = "The birthplace of all Sparks.";
            galaxy1.Status = OdysseyGalaxyStatus.Unlocked;
            CreateDefaultLevels(galaxy1, 10, 50, OdysseyDifficulty.Easy);
            _galaxies.Add(galaxy1);

            var galaxy2 = new OdysseyGalaxyData("galaxy_void", "Void Expanse", 1,
                new Color(0.3f, 0.1f, 0.5f), new Color(0.5f, 0.2f, 0.7f));
            galaxy2.Description = "Where darkness reigns supreme.";
            galaxy2.RequiredStarsToUnlock = 15;
            galaxy2.RequiredGalaxyID = "galaxy_nova";
            CreateDefaultLevels(galaxy2, 10, 80, OdysseyDifficulty.Normal);
            _galaxies.Add(galaxy2);
        }

        private void CreateDefaultLevels(OdysseyGalaxyData galaxy, int count, int baseHeight, OdysseyDifficulty difficulty)
        {
            for (int i = 0; i < count; i++)
            {
                var level = new OdysseyLevelData(
                    $"{galaxy.ID}_level_{i:D2}",
                    $"Level {i + 1}",
                    i,
                    i == count - 1 ? OdysseyLevelType.Boss : OdysseyLevelType.Normal,
                    difficulty,
                    baseHeight + (i * 20)
                );

                level.Status = i == 0 ? OdysseyLevelStatus.Unlocked : OdysseyLevelStatus.Locked;
                galaxy.Levels.Add(level);
            }
        }

        #endregion

        #region === EVENT SUBSCRIPTIONS ===

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        #endregion

        #region === GALAXY MANAGEMENT ===

        /// <summary>
        /// Galaksi seç
        /// </summary>
        public bool SelectGalaxy(string galaxyID)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            if (galaxy == null)
            {
                Log($"Galaxy not found: {galaxyID}");
                return false;
            }

            if (galaxy.IsLocked)
            {
                Log($"Galaxy is locked: {galaxyID}");
                return false;
            }

            _currentGalaxy = galaxy;
            _currentGalaxyID = galaxyID;

            EventBus.Publish(new GalaxySelectedEvent(galaxyID, galaxy));
            Log($"Galaxy selected: {galaxy.DisplayName}");

            return true;
        }

        /// <summary>
        /// Galaksi kilit açma kontrolü
        /// </summary>
        public bool CanUnlockGalaxy(string galaxyID)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            if (galaxy == null || !galaxy.IsLocked) return false;

            // Yeterli yıldız var mı?
            if (_totalStarsEarned < galaxy.RequiredStarsToUnlock)
                return false;

            // Önceki galaksi tamamlandı mı?
            if (!string.IsNullOrEmpty(galaxy.RequiredGalaxyID))
            {
                var requiredGalaxy = GetGalaxyByID(galaxy.RequiredGalaxyID);
                if (requiredGalaxy == null || !requiredGalaxy.IsCompleted)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Galaksi kilidini aç
        /// </summary>
        public bool TryUnlockGalaxy(string galaxyID)
        {
            if (!CanUnlockGalaxy(galaxyID))
                return false;

            var galaxy = GetGalaxyByID(galaxyID);
            galaxy.Status = OdysseyGalaxyStatus.Unlocked;

            // İlk level'ı aç
            if (galaxy.Levels.Count > 0)
            {
                galaxy.Levels[0].Status = OdysseyLevelStatus.Unlocked;
            }

            SaveProgress();

            EventBus.Publish(new GalaxyUnlockedEvent(galaxyID, galaxy.DisplayName, galaxy.GalaxyIndex));
            Log($"Galaxy unlocked: {galaxy.DisplayName}");

            return true;
        }

        /// <summary>
        /// ID ile galaksi bul
        /// </summary>
        public OdysseyGalaxyData GetGalaxyByID(string galaxyID)
        {
            return _galaxies.Find(g => g.ID == galaxyID);
        }

        /// <summary>
        /// Index ile galaksi al
        /// </summary>
        public OdysseyGalaxyData GetGalaxyByIndex(int index)
        {
            if (index < 0 || index >= _galaxies.Count) return null;
            return _galaxies[index];
        }

        #endregion

        #region === LEVEL MANAGEMENT ===

        /// <summary>
        /// Level seç
        /// </summary>
        public bool SelectLevel(string galaxyID, string levelID)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            if (galaxy == null || galaxy.IsLocked) return false;

            var level = galaxy.GetLevelByID(levelID);
            if (level == null || level.IsLocked) return false;

            _currentGalaxy = galaxy;
            _currentGalaxyID = galaxyID;
            _currentLevel = level;
            _currentLevelID = levelID;

            EventBus.Publish(new OdysseyLevelSelectedEvent(galaxyID, levelID, level));
            Log($"Level selected: {level.DisplayName} in {galaxy.DisplayName}");

            return true;
        }

        /// <summary>
        /// Aktif level'ı başlat
        /// </summary>
        public bool StartCurrentLevel()
        {
            if (_currentLevel == null)
            {
                Log("No level selected to start");
                return false;
            }

            // Session sıfırla
            ResetSession();
            _isInOdysseyLevel = true;

            // Level modifiyelerini uygula
            ApplyLevelModifiers(_currentLevel);

            // Attempt sayısını artır
            _currentLevel.AttemptCount++;

            EventBus.Publish(new OdysseyLevelStartedEvent(
                _currentGalaxyID, _currentLevelID, _currentLevel.LevelType));

            // Intro dialogue varsa göster
            if (_currentLevel.HasIntroDialogue)
            {
                ShowLevelDialogue(_currentLevel.IntroDialogueID);
            }

            Log($"Level started: {_currentLevel.DisplayName}");
            return true;
        }

        /// <summary>
        /// Level modifiyelerini uygula
        /// </summary>
        private void ApplyLevelModifiers(OdysseyLevelData level)
        {
            // DifficultyManager varsa modifiyeleri uygula
            // Bu, VoidController ve diğer sistemlere ayarları iletir

            // Örnek: Void hızı
            // if (VoidController.HasInstance)
            //     VoidController.Instance.SetSpeedMultiplier(level.VoidSpeedMultiplier);

            // Örnek: Yerçekimi
            // Physics2D.gravity = new Vector2(0, -9.81f * level.GravityMultiplier);

            Log($"Applied modifiers: {level.Modifiers}");
        }

        /// <summary>
        /// Level'ı tamamla (başarı durumuna göre)
        /// </summary>
        public void CompleteCurrentLevel(bool success, int finalHeight, float elapsedTime, 
            int maxCombo, int collectibles)
        {
            if (!_isInOdysseyLevel || _currentLevel == null)
            {
                Log("No active Odyssey level to complete");
                return;
            }

            _isInOdysseyLevel = false;

            if (!success)
            {
                // Başarısız
                float progressAchieved = finalHeight > 0 
                    ? (float)finalHeight / _currentLevel.TargetHeight 
                    : 0f;

                EventBus.Publish(new OdysseyLevelFailedEvent(
                    _currentGalaxyID, _currentLevelID, "Failed", progressAchieved));

                Log($"Level failed: {_currentLevel.DisplayName} - Progress: {progressAchieved:P0}");
                return;
            }

            // Yıldız hesapla
            int starsEarned = _currentLevel.StarRequirements.CalculateStars(
                finalHeight, elapsedTime, maxCombo, collectibles);

            if (starsEarned == 0)
            {
                // Hedefe ulaşılamadı
                EventBus.Publish(new OdysseyLevelFailedEvent(
                    _currentGalaxyID, _currentLevelID, "Target not reached", 
                    (float)finalHeight / _currentLevel.TargetHeight));
                return;
            }

            // İlk tamamlama mı?
            bool isFirstCompletion = !_currentLevel.IsCompleted;
            bool isNewRecord = starsEarned > _currentLevel.BestStars;
            bool isFirstPerfect = isNewRecord && starsEarned == 3 && _currentLevel.BestStars < 3;

            int previousStars = _currentLevel.BestStars;

            // Best değerlerini güncelle
            if (starsEarned > _currentLevel.BestStars)
            {
                _currentLevel.BestStars = starsEarned;
            }
            if (finalHeight > _currentLevel.BestHeight)
            {
                _currentLevel.BestHeight = finalHeight;
            }
            if (_currentLevel.BestTime == 0 || elapsedTime < _currentLevel.BestTime)
            {
                _currentLevel.BestTime = elapsedTime;
            }

            // Status güncelle
            if (_currentLevel.Status < OdysseyLevelStatus.Completed)
            {
                _currentLevel.Status = OdysseyLevelStatus.Completed;
                _totalLevelsCompleted++;
            }
            if (_currentLevel.BestStars >= 3)
            {
                _currentLevel.Status = OdysseyLevelStatus.Perfected;
            }

            // Toplam yıldızları güncelle
            if (isNewRecord)
            {
                _totalStarsEarned += (starsEarned - previousStars);
            }

            // Ödülleri hesapla ve ver
            var rewards = CalculateAndGrantRewards(starsEarned, isFirstCompletion, isFirstPerfect);

            // Sonraki level'ı aç
            if (_autoUnlockNextLevel)
            {
                UnlockNextLevel();
            }

            // Galaksi tamamlama kontrolü
            CheckGalaxyCompletion();

            // Yıldız milestone kontrolü
            CheckStarMilestones();

            // Kaydet
            SaveProgress();

            // Event yayınla
            EventBus.Publish(new OdysseyLevelCompletedEvent(
                _currentGalaxyID, _currentLevelID, starsEarned, 
                previousStars, isNewRecord, rewards));

            EventBus.Publish(new OdysseyProgressUpdatedEvent(
                _totalStarsEarned, _totalLevelsCompleted, TotalLevels));

            // Outro dialogue varsa göster
            if (_currentLevel.HasOutroDialogue)
            {
                ShowLevelDialogue(_currentLevel.OutroDialogueID);
            }

            Log($"Level completed: {_currentLevel.DisplayName} - {starsEarned} stars " +
                $"(Previous: {previousStars}, New Record: {isNewRecord})");
        }

        /// <summary>
        /// Ödülleri hesapla ve ver
        /// </summary>
        private OdysseyLevelRewards CalculateAndGrantRewards(int stars, bool isFirstCompletion, bool isFirstPerfect)
        {
            var rewards = _currentLevel.Rewards;
            var (starDust, nexusTokens) = rewards.GetRewards(stars, isFirstCompletion, isFirstPerfect);

            // StarDust ver
            if (starDust > 0 && SparksRoomManager.HasInstance)
            {
                SparksRoomManager.Instance.AddStarDust(starDust);
            }

            // Nexus Tokens ver
            if (nexusTokens > 0 && NexusManager.HasInstance)
            {
                NexusManager.Instance.AddTokens(nexusTokens, $"Odyssey: {_currentLevel.DisplayName}");
            }

            // Özel ödül kontrolü
            if (!string.IsNullOrEmpty(rewards.SpecialRewardID) && 
                stars >= rewards.RequiredStarsForSpecial &&
                SparksRoomManager.HasInstance)
            {
                SparksRoomManager.Instance.UnlockSparkByRequirement(rewards.SpecialRewardID);
            }

            Log($"Rewards granted - StarDust: {starDust}, NexusTokens: {nexusTokens}");

            return rewards;
        }

        /// <summary>
        /// Sonraki level'ı aç
        /// </summary>
        private void UnlockNextLevel()
        {
            if (_currentGalaxy == null || _currentLevel == null) return;

            int nextIndex = _currentLevel.LevelIndex + 1;
            
            if (nextIndex < _currentGalaxy.Levels.Count)
            {
                var nextLevel = _currentGalaxy.Levels[nextIndex];
                if (nextLevel.Status == OdysseyLevelStatus.Locked)
                {
                    nextLevel.Status = OdysseyLevelStatus.Unlocked;

                    EventBus.Publish(new OdysseyLevelUnlockedEvent(
                        _currentGalaxyID, nextLevel.ID, nextIndex));

                    Log($"Next level unlocked: {nextLevel.DisplayName}");
                }
            }
        }

        /// <summary>
        /// Galaksi tamamlama kontrolü
        /// </summary>
        private void CheckGalaxyCompletion()
        {
            if (_currentGalaxy == null) return;

            bool allCompleted = _currentGalaxy.Levels.All(l => l.IsCompleted);
            
            if (allCompleted && _currentGalaxy.Status < OdysseyGalaxyStatus.Completed)
            {
                _currentGalaxy.Status = OdysseyGalaxyStatus.Completed;

                // Tamamlama ödülleri
                int bonusStarDust = _currentGalaxy.CompletionBonusStarDust;
                int bonusTokens = _currentGalaxy.CompletionBonusTokens;

                if (bonusStarDust > 0 && SparksRoomManager.HasInstance)
                {
                    SparksRoomManager.Instance.AddStarDust(bonusStarDust);
                }

                if (bonusTokens > 0 && NexusManager.HasInstance)
                {
                    NexusManager.Instance.AddTokens(bonusTokens, $"Galaxy Complete: {_currentGalaxy.DisplayName}");
                }

                // Özel ödül (Spark vb.)
                if (!string.IsNullOrEmpty(_currentGalaxy.CompletionRewardID) && SparksRoomManager.HasInstance)
                {
                    SparksRoomManager.Instance.UnlockSparkByRequirement(_currentGalaxy.CompletionRewardID);
                }

                EventBus.Publish(new GalaxyCompletedEvent(
                    _currentGalaxyID, _currentGalaxy.DisplayName,
                    _currentGalaxy.TotalStarsEarned, _currentGalaxy.MaxPossibleStars));

                Log($"Galaxy completed: {_currentGalaxy.DisplayName}!");

                // Sonraki galaksiyi kontrol et
                TryUnlockNextGalaxy();
            }

            // Mükemmel tamamlama kontrolü
            bool allPerfected = _currentGalaxy.Levels.All(l => l.IsPerfected);
            if (allPerfected && _currentGalaxy.Status < OdysseyGalaxyStatus.Perfected)
            {
                _currentGalaxy.Status = OdysseyGalaxyStatus.Perfected;
                Log($"Galaxy perfected: {_currentGalaxy.DisplayName}!");
            }
        }

        /// <summary>
        /// Sonraki galaksiyi açmayı dene
        /// </summary>
        private void TryUnlockNextGalaxy()
        {
            int nextIndex = _currentGalaxy.GalaxyIndex + 1;
            
            if (nextIndex < _galaxies.Count)
            {
                var nextGalaxy = _galaxies[nextIndex];
                if (CanUnlockGalaxy(nextGalaxy.ID))
                {
                    TryUnlockGalaxy(nextGalaxy.ID);
                }
            }
        }

        /// <summary>
        /// Yıldız milestone kontrolü
        /// </summary>
        private void CheckStarMilestones()
        {
            if (_database == null) return;

            foreach (var milestone in _database.StarMilestones)
            {
                if (milestone.IsClaimed) continue;
                
                if (_totalStarsEarned >= milestone.RequiredStars)
                {
                    ClaimMilestone(milestone);
                }
            }
        }

        private void ClaimMilestone(StarMilestone milestone)
        {
            milestone.IsClaimed = true;

            // Ödülleri ver
            if (SparksRoomManager.HasInstance)
            {
                SparksRoomManager.Instance.AddStarDust(milestone.StarDustReward);
            }

            if (NexusManager.HasInstance && milestone.NexusTokenReward > 0)
            {
                NexusManager.Instance.AddTokens(milestone.NexusTokenReward, 
                    $"Star Milestone: {milestone.MilestoneName}");
            }

            if (!string.IsNullOrEmpty(milestone.SpecialRewardID) && SparksRoomManager.HasInstance)
            {
                SparksRoomManager.Instance.UnlockSparkByRequirement(milestone.SpecialRewardID);
            }

            EventBus.Publish(new StarMilestoneReachedEvent(
                milestone.RequiredStars, milestone.SpecialRewardID, milestone.MilestoneName));

            Log($"Star milestone claimed: {milestone.MilestoneName} ({milestone.RequiredStars} stars)");
        }

        #endregion

        #region === QUERIES ===

        /// <summary>
        /// Belirli galaksideki level'ı al
        /// </summary>
        public OdysseyLevelData GetLevel(string galaxyID, string levelID)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            return galaxy?.GetLevelByID(levelID);
        }

        /// <summary>
        /// Belirli galaksideki level'ı index ile al
        /// </summary>
        public OdysseyLevelData GetLevel(string galaxyID, int levelIndex)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            return galaxy?.GetLevel(levelIndex);
        }

        /// <summary>
        /// Açık galaksileri getir
        /// </summary>
        public List<OdysseyGalaxyData> GetUnlockedGalaxies()
        {
            return _galaxies.Where(g => !g.IsLocked).ToList();
        }

        /// <summary>
        /// Sonraki açılacak galaksiyi getir
        /// </summary>
        public OdysseyGalaxyData GetNextLockedGalaxy()
        {
            return _galaxies.FirstOrDefault(g => g.IsLocked);
        }

        /// <summary>
        /// Belirli galaksideki açık level sayısı
        /// </summary>
        public int GetUnlockedLevelCount(string galaxyID)
        {
            var galaxy = GetGalaxyByID(galaxyID);
            if (galaxy == null) return 0;
            return galaxy.Levels.Count(l => !l.IsLocked);
        }

        #endregion

        #region === SESSION MANAGEMENT ===

        private void ResetSession()
        {
            _sessionStartTime = Time.time;
            _sessionHeight = 0;
            _sessionMaxCombo = 0;
            _sessionCollectibles = 0;
            _sessionLaunches = 0;
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.GameOver && _isInOdysseyLevel)
            {
                // Oyun bitti - level başarısız
                float elapsedTime = Time.time - _sessionStartTime;
                CompleteCurrentLevel(false, _sessionHeight, elapsedTime, 
                    _sessionMaxCombo, _sessionCollectibles);
            }
        }

        private void OnHeightChanged(HeightChangedEvent evt)
        {
            if (!_isInOdysseyLevel) return;
            _sessionHeight = Mathf.Max(_sessionHeight, Mathf.FloorToInt(evt.CurrentHeight));

            // Hedef yüksekliğe ulaşıldı mı?
            if (_currentLevel != null && 
                _currentLevel.LevelType == OdysseyLevelType.Normal &&
                _sessionHeight >= _currentLevel.TargetHeight)
            {
                // Otomatik tamamlama (Normal level için)
                float elapsedTime = Time.time - _sessionStartTime;
                CompleteCurrentLevel(true, _sessionHeight, elapsedTime, 
                    _sessionMaxCombo, _sessionCollectibles);
            }
        }

        private void OnComboMilestone(ComboMilestoneEvent evt)
        {
            if (!_isInOdysseyLevel) return;
            _sessionMaxCombo = Mathf.Max(_sessionMaxCombo, evt.ComboCount);
        }

        private void OnLootCollected(LootCollectedEvent evt)
        {
            if (!_isInOdysseyLevel) return;
            _sessionCollectibles += evt.Amount;
        }

        private void OnSparkLaunched(SparkLaunchedEvent evt)
        {
            if (!_isInOdysseyLevel) return;
            _sessionLaunches++;
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            if (!_isInOdysseyLevel) return;

            float elapsedTime = Time.time - _sessionStartTime;

            // Survival modu için başarı kontrolü
            if (_currentLevel?.LevelType == OdysseyLevelType.Survival)
            {
                bool success = elapsedTime >= _currentLevel.TimeLimit;
                CompleteCurrentLevel(success, _sessionHeight, elapsedTime, 
                    _sessionMaxCombo, _sessionCollectibles);
            }
            else
            {
                // Normal mod - başarısız
                CompleteCurrentLevel(false, _sessionHeight, elapsedTime, 
                    _sessionMaxCombo, _sessionCollectibles);
            }
        }

        #endregion

        #region === DIALOGUE ===

        private void ShowLevelDialogue(string dialogueID)
        {
            if (string.IsNullOrEmpty(dialogueID) || _database == null) return;

            var dialogue = _database.GetDialogue(dialogueID);
            if (dialogue == null) return;

            // İlk satırı göster
            if (dialogue.Lines.Count > 0)
            {
                var line = dialogue.Lines[0];
                EventBus.Publish(new StoryDialogueEvent(
                    dialogueID, line.CharacterName, line.Text, line.CharacterPortrait));
            }
        }

        #endregion

        #region === SAVE / LOAD ===

        public void SaveProgress()
        {
            try
            {
                var saveData = new OdysseySaveData
                {
                    TotalStarsEarned = _totalStarsEarned,
                    TotalLevelsCompleted = _totalLevelsCompleted,
                    LastPlayedGalaxyID = _currentGalaxyID,
                    LastPlayedLevelID = _currentLevelID
                };

                foreach (var galaxy in _galaxies)
                {
                    var galaxyEntry = new OdysseySaveData.GalaxySaveEntry
                    {
                        GalaxyID = galaxy.ID,
                        StatusInt = (int)galaxy.Status
                    };

                    foreach (var level in galaxy.Levels)
                    {
                        galaxyEntry.Levels.Add(new OdysseySaveData.LevelSaveEntry
                        {
                            LevelID = level.ID,
                            StatusInt = (int)level.Status,
                            BestStars = level.BestStars,
                            BestHeight = level.BestHeight,
                            BestTime = level.BestTime,
                            AttemptCount = level.AttemptCount
                        });
                    }

                    saveData.Galaxies.Add(galaxyEntry);
                }

                string json = JsonUtility.ToJson(saveData, true);
                PlayerPrefs.SetString(SAVE_KEY, json);
                PlayerPrefs.Save();

                Log("Progress saved");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OdysseyManager] Save failed: {ex.Message}");
            }
        }

        public void LoadProgress()
        {
            try
            {
                if (!PlayerPrefs.HasKey(SAVE_KEY))
                {
                    Log("No save data found");
                    return;
                }

                string json = PlayerPrefs.GetString(SAVE_KEY);
                var saveData = JsonUtility.FromJson<OdysseySaveData>(json);

                _totalStarsEarned = saveData.TotalStarsEarned;
                _totalLevelsCompleted = saveData.TotalLevelsCompleted;

                foreach (var galaxySave in saveData.Galaxies)
                {
                    var galaxy = GetGalaxyByID(galaxySave.GalaxyID);
                    if (galaxy == null) continue;

                    galaxy.Status = (OdysseyGalaxyStatus)galaxySave.StatusInt;

                    foreach (var levelSave in galaxySave.Levels)
                    {
                        var level = galaxy.GetLevelByID(levelSave.LevelID);
                        if (level == null) continue;

                        level.Status = (OdysseyLevelStatus)levelSave.StatusInt;
                        level.BestStars = levelSave.BestStars;
                        level.BestHeight = levelSave.BestHeight;
                        level.BestTime = levelSave.BestTime;
                        level.AttemptCount = levelSave.AttemptCount;
                    }
                }

                Log($"Progress loaded - Stars: {_totalStarsEarned}, Completed: {_totalLevelsCompleted}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OdysseyManager] Load failed: {ex.Message}");
            }
        }

        [ContextMenu("🗑️ Clear All Progress")]
        public void ClearAllProgress()
        {
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();

            _totalStarsEarned = 0;
            _totalLevelsCompleted = 0;
            _currentGalaxy = null;
            _currentLevel = null;
            _currentGalaxyID = "";
            _currentLevelID = "";

            InitializeGalaxies();

            Log("All progress cleared!");
        }

        #endregion

        #region === DEBUG ===

        private void Log(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[OdysseyManager] {message}");
            }
        }

        [ContextMenu("⭐ Add 10 Stars (Debug)")]
        private void DebugAdd10Stars()
        {
            _totalStarsEarned += 10;
            SaveProgress();
            Log($"Debug: Added 10 stars. Total: {_totalStarsEarned}");
        }

        [ContextMenu("🔓 Unlock All Galaxies (Debug)")]
        private void DebugUnlockAllGalaxies()
        {
            foreach (var galaxy in _galaxies)
            {
                galaxy.Status = OdysseyGalaxyStatus.Unlocked;
                foreach (var level in galaxy.Levels)
                {
                    level.Status = OdysseyLevelStatus.Unlocked;
                }
            }
            SaveProgress();
            Log("Debug: All galaxies and levels unlocked!");
        }

        [ContextMenu("🏆 Complete Current Level (Debug)")]
        private void DebugCompleteCurrentLevel()
        {
            if (_currentLevel != null)
            {
                CompleteCurrentLevel(true, _currentLevel.TargetHeight + 50, 60f, 10, 100);
            }
        }

        [ContextMenu("📋 Log Status")]
        private void DebugLogStatus()
        {
            Debug.Log($"=== ODYSSEY STATUS ===");
            Debug.Log($"Total Stars: {_totalStarsEarned}");
            Debug.Log($"Levels Completed: {_totalLevelsCompleted}/{TotalLevels}");
            Debug.Log($"Progress: {OverallProgress:F1}%");
            Debug.Log($"Current Galaxy: {_currentGalaxy?.DisplayName ?? "None"}");
            Debug.Log($"Current Level: {_currentLevel?.DisplayName ?? "None"}");
            Debug.Log($"In Odyssey Level: {_isInOdysseyLevel}");

            foreach (var galaxy in _galaxies)
            {
                Debug.Log($"  {galaxy.DisplayName} ({galaxy.Status}) - " +
                    $"{galaxy.CompletedLevelCount}/{galaxy.LevelCount} levels, " +
                    $"{galaxy.TotalStarsEarned}/{galaxy.MaxPossibleStars} stars");
            }
        }

        #endregion
    }
}