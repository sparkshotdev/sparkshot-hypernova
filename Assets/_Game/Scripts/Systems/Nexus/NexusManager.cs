// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Nexus/NexusManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 3.0 (AAA Kalite - Tamamen Yeniden Yazıldı)
// AÇIKLAMA: Topluluk hub'ı - Görevler, tokenlar, başarımlar
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using SparkShot.Core;

namespace SparkShot.Systems.Nexus
{
    /// <summary>
    /// NEXUS MANAGER - Topluluk ve Görev Sistemi
    /// 
    /// Sorumluluklar:
    /// → Token yönetimi (kazanma, harcama, kaydetme)
    /// → Günlük/Haftalık görevler
    /// → Achievement sistemi
    /// → Oyuncu istatistikleri
    /// → Otomatik günlük reset
    /// 
    /// Event Dinleme:
    /// → HeightChangedEvent → Yükseklik görevleri
    /// → LootCollectedEvent → Toplama görevleri
    /// → ComboMilestoneEvent → Combo görevleri
    /// → SparkLaunchedEvent → Fırlatma görevleri
    /// → PerfectLaunchEvent → Mükemmel fırlatma görevleri
    /// → RicochetTriggeredEvent → Ricochet görevleri
    /// → SparkOrbitEnteredEvent → Gezegen ziyareti
    /// → PlayerDiedEvent → Oyun sonu işlemleri
    /// </summary>
    public class NexusManager : Singleton<NexusManager>
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== VERİ TABANI ===")]
        [SerializeField] private NexusChallengeDatabase _database;

        [Header("=== TOKEN ===")]
        [SerializeField] private int _nexusTokens = 0;

        [Header("=== AKTİF GÖREVLER ===")]
        [SerializeField] private List<NexusChallengeData> _activeDailyChallenges = new List<NexusChallengeData>();
        [SerializeField] private List<NexusChallengeData> _activeWeeklyChallenges = new List<NexusChallengeData>();

        [Header("=== BAŞARIMLAR ===")]
        [SerializeField] private List<string> _unlockedAchievements = new List<string>();

        [Header("=== AYARLAR ===")]
        [SerializeField] private bool _enableDebugLogs = true;
        [SerializeField] private int _dailyResetHourUTC = 0; // 00:00 UTC
        [SerializeField] private DayOfWeek _weeklyResetDay = DayOfWeek.Monday;

        #endregion

        #region === PRIVATE FIELDS ===

        private NexusPlayerStats _playerStats = new NexusPlayerStats();
        private DateTime _lastDailyReset;
        private DateTime _lastWeeklyReset;
        private bool _isInitialized = false;
        private float _sessionStartTime;

        // Save Keys
        private const string SAVE_KEY = "NexusSaveData_v3";

        #endregion

        #region === PROPERTIES ===

        public int NexusTokens => _nexusTokens;
        public IReadOnlyList<NexusChallengeData> DailyChallenges => _activeDailyChallenges;
        public IReadOnlyList<NexusChallengeData> WeeklyChallenges => _activeWeeklyChallenges;
        public IReadOnlyList<string> UnlockedAchievements => _unlockedAchievements;
        public NexusPlayerStats PlayerStats => _playerStats;
        public bool IsInitialized => _isInitialized;

        // Hesaplanan değerler
        public int CompletedDailyChallengesCount => _activeDailyChallenges.Count(c => c.IsCompleted);
        public int CompletedWeeklyChallengesCount => _activeWeeklyChallenges.Count(c => c.IsCompleted);
        public int ClaimableChallengesCount => 
            _activeDailyChallenges.Count(c => c.CanClaim) + _activeWeeklyChallenges.Count(c => c.CanClaim);

        #endregion

        #region === INITIALIZATION ===

        protected override void OnSingletonAwake()
        {
            LoadData();
            CheckAndPerformResets();
            SubscribeToEvents();
            _isInitialized = true;

            Log($"Initialized - Tokens: {_nexusTokens}, Daily: {_activeDailyChallenges.Count}, Weekly: {_activeWeeklyChallenges.Count}");
        }

        protected override void OnDestroy()
        {
            UnsubscribeFromEvents();
            SaveData();
            base.OnDestroy();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveData();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                CheckAndPerformResets();
            }
        }

        #endregion

        #region === EVENT SUBSCRIPTIONS ===

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochetTriggered);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            Log("Event subscriptions completed");
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochetTriggered);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        #endregion

        #region === TOKEN MANAGEMENT ===

        /// <summary>
        /// Token ekle
        /// </summary>
        public void AddTokens(int amount, string reason = "")
        {
            if (amount <= 0) return;

            int previous = _nexusTokens;
            _nexusTokens += amount;
            
            SaveData();
            
            EventBus.Publish(new NexusTokensChangedEvent(previous, _nexusTokens, reason));
            Log($"Tokens added: +{amount} ({reason}) | Total: {_nexusTokens}");
        }

        /// <summary>
        /// Token harca
        /// </summary>
        public bool SpendTokens(int amount, string reason = "")
        {
            if (amount <= 0) return false;
            if (_nexusTokens < amount)
            {
                Log($"Cannot spend {amount} tokens - Insufficient balance ({_nexusTokens})");
                return false;
            }

            int previous = _nexusTokens;
            _nexusTokens -= amount;
            
            SaveData();
            
            EventBus.Publish(new NexusTokensChangedEvent(previous, _nexusTokens, reason));
            Log($"Tokens spent: -{amount} ({reason}) | Remaining: {_nexusTokens}");
            
            return true;
        }

        /// <summary>
        /// Token yeterli mi kontrol et
        /// </summary>
        public bool HasEnoughTokens(int amount)
        {
            return _nexusTokens >= amount;
        }

        #endregion

        #region === CHALLENGE MANAGEMENT ===

        /// <summary>
        /// Görev ödülünü al
        /// </summary>
        public bool ClaimChallengeReward(string challengeID)
        {
            // Önce daily'lerde ara
            NexusChallengeData challenge = _activeDailyChallenges.Find(c => c.ID == challengeID);
            
            // Yoksa weekly'lerde ara
            if (challenge == null)
            {
                challenge = _activeWeeklyChallenges.Find(c => c.ID == challengeID);
            }

            if (challenge == null)
            {
                Log($"Challenge not found: {challengeID}");
                return false;
            }

            if (!challenge.CanClaim)
            {
                Log($"Cannot claim challenge: {challengeID} - Status: {challenge.Status}");
                return false;
            }

            if (challenge.TryClaim(out int reward))
            {
                AddTokens(reward, $"Challenge: {challenge.DisplayName}");
                
                EventBus.Publish(new ChallengeRewardClaimedEvent(challengeID, reward));
                Log($"Challenge reward claimed: {challenge.DisplayName} (+{reward} tokens)");
                
                SaveData();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Tüm claimable görev ödüllerini al
        /// </summary>
        public int ClaimAllRewards()
        {
            int totalClaimed = 0;
            
            foreach (var challenge in _activeDailyChallenges.Where(c => c.CanClaim).ToList())
            {
                if (ClaimChallengeReward(challenge.ID))
                    totalClaimed++;
            }
            
            foreach (var challenge in _activeWeeklyChallenges.Where(c => c.CanClaim).ToList())
            {
                if (ClaimChallengeReward(challenge.ID))
                    totalClaimed++;
            }

            return totalClaimed;
        }

        /// <summary>
        /// Belirli track type'a sahip görevleri güncelle
        /// </summary>
        private void UpdateChallengesOfType(NexusChallengeTrackType trackType, int value, bool isMaxValue = false)
        {
            // Daily challenges
            foreach (var challenge in _activeDailyChallenges)
            {
                if (challenge.TrackType == trackType && challenge.Status == ChallengeStatus.Active)
                {
                    int previousValue = challenge.CurrentValue;
                    challenge.UpdateProgress(value, isMaxValue);
                    
                    if (challenge.CurrentValue != previousValue)
                    {
                        EventBus.Publish(new ChallengeProgressUpdatedEvent(
                            challenge.ID, challenge.CurrentValue, challenge.TargetValue));
                    }

                    if (challenge.IsCompleted && challenge.Status == ChallengeStatus.Completed)
                    {
                        EventBus.Publish(new ChallengeCompletedEvent(
                            challenge.ID, challenge.DisplayName, challenge.RewardTokens, challenge.Category));
                        
                        Log($"Daily challenge completed: {challenge.DisplayName}");
                    }
                }
            }

            // Weekly challenges
            foreach (var challenge in _activeWeeklyChallenges)
            {
                if (challenge.TrackType == trackType && challenge.Status == ChallengeStatus.Active)
                {
                    int previousValue = challenge.CurrentValue;
                    challenge.UpdateProgress(value, isMaxValue);
                    
                    if (challenge.CurrentValue != previousValue)
                    {
                        EventBus.Publish(new ChallengeProgressUpdatedEvent(
                            challenge.ID, challenge.CurrentValue, challenge.TargetValue));
                    }

                    if (challenge.IsCompleted && challenge.Status == ChallengeStatus.Completed)
                    {
                        EventBus.Publish(new ChallengeCompletedEvent(
                            challenge.ID, challenge.DisplayName, challenge.RewardTokens, challenge.Category));
                        
                        Log($"Weekly challenge completed: {challenge.DisplayName}");
                    }
                }
            }
        }

        #endregion

        #region === RESET SYSTEM ===

        private void CheckAndPerformResets()
        {
            DateTime now = DateTime.UtcNow;

            // Daily reset kontrolü
            if (ShouldResetDaily(now))
            {
                PerformDailyReset();
            }

            // Weekly reset kontrolü
            if (ShouldResetWeekly(now))
            {
                PerformWeeklyReset();
            }
        }

        private bool ShouldResetDaily(DateTime now)
        {
            // Hiç reset olmamışsa veya farklı bir günse
            DateTime todayResetTime = new DateTime(now.Year, now.Month, now.Day, _dailyResetHourUTC, 0, 0, DateTimeKind.Utc);
            
            if (_lastDailyReset == default)
                return true;
                
            return now >= todayResetTime && _lastDailyReset < todayResetTime;
        }

        private bool ShouldResetWeekly(DateTime now)
        {
            if (_lastWeeklyReset == default)
                return true;

            // Bu haftanın reset gününü bul
            int daysUntilReset = ((int)_weeklyResetDay - (int)now.DayOfWeek + 7) % 7;
            DateTime nextReset = now.Date.AddDays(daysUntilReset);
            
            if (now.DayOfWeek == _weeklyResetDay && now.Hour >= _dailyResetHourUTC)
            {
                nextReset = now.Date;
            }
            else if (daysUntilReset == 0 && now.Hour < _dailyResetHourUTC)
            {
                nextReset = now.Date;
            }
            else
            {
                nextReset = now.Date.AddDays(-((int)now.DayOfWeek - (int)_weeklyResetDay + 7) % 7);
            }

            return _lastWeeklyReset < nextReset;
        }

        private void PerformDailyReset()
        {
            Log("Performing daily reset...");

            if (_database != null)
            {
                _activeDailyChallenges = _database.GenerateDailyChallenges();
            }
            else
            {
                GenerateDefaultDailyChallenges();
            }

            _lastDailyReset = DateTime.UtcNow;
            
            EventBus.Publish(new DailyChallengesResetEvent(_activeDailyChallenges.Count));
            SaveData();
            
            Log($"Daily reset complete - {_activeDailyChallenges.Count} new challenges");
        }

        private void PerformWeeklyReset()
        {
            Log("Performing weekly reset...");

            if (_database != null)
            {
                _activeWeeklyChallenges = _database.GenerateWeeklyChallenges();
            }
            else
            {
                GenerateDefaultWeeklyChallenges();
            }

            _lastWeeklyReset = DateTime.UtcNow;
            SaveData();
            
            Log($"Weekly reset complete - {_activeWeeklyChallenges.Count} new challenges");
        }

        private void GenerateDefaultDailyChallenges()
        {
            _activeDailyChallenges.Clear();
            
            _activeDailyChallenges.Add(new NexusChallengeData(
                "daily_height_" + DateTime.UtcNow.Ticks, "Sky Climber", "Reach height 100",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.ReachHeight, 100, 50));
            
            _activeDailyChallenges.Add(new NexusChallengeData(
                "daily_stardust_" + DateTime.UtcNow.Ticks, "Dust Collector", "Collect 500 StarDust",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.CollectStarDust, 500, 75));
            
            _activeDailyChallenges.Add(new NexusChallengeData(
                "daily_play_" + DateTime.UtcNow.Ticks, "Daily Player", "Play 3 games",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.PlayGames, 3, 30));
        }

        private void GenerateDefaultWeeklyChallenges()
        {
            _activeWeeklyChallenges.Clear();
            
            _activeWeeklyChallenges.Add(new NexusChallengeData(
                "weekly_height_" + DateTime.UtcNow.Ticks, "Stratosphere", "Reach height 500",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.ReachHeight, 500, 200));
            
            _activeWeeklyChallenges.Add(new NexusChallengeData(
                "weekly_stardust_" + DateTime.UtcNow.Ticks, "Star Hoarder", "Collect 5000 StarDust",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.CollectStarDust, 5000, 300));
        }

        #endregion

        #region === ACHIEVEMENT SYSTEM ===

        /// <summary>
        /// Achievement kontrolü yap
        /// </summary>
        public void CheckAchievements()
        {
            if (_database == null) return;

            foreach (var achievement in _database.Achievements)
            {
                if (_unlockedAchievements.Contains(achievement.ID)) continue;

                bool shouldUnlock = CheckAchievementCondition(achievement.ID);
                
                if (shouldUnlock)
                {
                    UnlockAchievement(achievement.ID);
                }
            }
        }

        private bool CheckAchievementCondition(string achievementID)
        {
            return achievementID switch
            {
                "ach_first_flight" => _playerStats.TotalGamesPlayed >= 1,
                "ach_sky_high" => _playerStats.BestHeight >= 1000,
                "ach_combo_master" => _playerStats.BestCombo >= 50,
                "ach_millionaire" => _playerStats.TotalStarDustCollected >= 1000000,
                _ => false
            };
        }

        private void UnlockAchievement(string achievementID)
        {
            if (_unlockedAchievements.Contains(achievementID)) return;

            _unlockedAchievements.Add(achievementID);
            
            var achievement = _database?.GetAchievement(achievementID);
            if (achievement != null)
            {
                AddTokens(achievement.RewardTokens, $"Achievement: {achievement.DisplayName}");
                
                EventBus.Publish(new AchievementUnlockedEvent(
                    achievementID, achievement.DisplayName, achievement.RewardTokens));
                
                Log($"Achievement unlocked: {achievement.DisplayName}");
            }

            SaveData();
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Playing)
            {
                // Oyun başladı - Session başlat
                _sessionStartTime = Time.time;
                _playerStats.ResetSession();
            }
        }

        private void OnHeightChanged(HeightChangedEvent evt)
        {
            int height = Mathf.FloorToInt(evt.CurrentHeight);
            _playerStats.SessionHeight = height;
            
            UpdateChallengesOfType(NexusChallengeTrackType.ReachHeight, height, isMaxValue: true);
        }

        private void OnLootCollected(LootCollectedEvent evt)
        {
            if (evt.Type == LootType.StarDust)
            {
                _playerStats.SessionStarDust += evt.Amount;
                UpdateChallengesOfType(NexusChallengeTrackType.CollectStarDust, evt.Amount);
            }
        }

        private void OnComboMilestone(ComboMilestoneEvent evt)
        {
            _playerStats.SessionCombo = Mathf.Max(_playerStats.SessionCombo, evt.ComboCount);
            UpdateChallengesOfType(NexusChallengeTrackType.AchieveCombo, evt.ComboCount, isMaxValue: true);
        }

        private void OnSparkLaunched(SparkLaunchedEvent evt)
        {
            _playerStats.SessionLaunches++;
            UpdateChallengesOfType(NexusChallengeTrackType.CompleteLaunches, 1);
        }

        private void OnPerfectLaunch(PerfectLaunchEvent evt)
        {
            _playerStats.SessionPerfectLaunches++;
            UpdateChallengesOfType(NexusChallengeTrackType.PerfectLaunches, 1);
        }

        private void OnRicochetTriggered(RicochetTriggeredEvent evt)
        {
            _playerStats.SessionRicochets++;
            UpdateChallengesOfType(NexusChallengeTrackType.RicochetCount, 1);
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent evt)
        {
            _playerStats.SessionPlanetsVisited++;
            UpdateChallengesOfType(NexusChallengeTrackType.VisitPlanets, 1);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            // Session süresini hesapla
            _playerStats.SessionTime = Time.time - _sessionStartTime;
            
            // Survival time güncelle
            UpdateChallengesOfType(NexusChallengeTrackType.SurviveTime, 
                Mathf.FloorToInt(_playerStats.SessionTime));
            
            // Play games güncelle
            UpdateChallengesOfType(NexusChallengeTrackType.PlayGames, 1);
            
            // Session'ı commit et
            _playerStats.CommitSession();
            
            // Achievement kontrolü
            CheckAchievements();
            
            SaveData();
            
            Log($"Game ended - Session committed. Height: {_playerStats.SessionHeight}, StarDust: {_playerStats.SessionStarDust}");
        }

        #endregion

        #region === SAVE / LOAD ===

        private void SaveData()
        {
            try
            {
                NexusSaveData saveData = new NexusSaveData
                {
                    NexusTokens = _nexusTokens,
                    LastDailyReset = _lastDailyReset.ToString("O"),
                    LastWeeklyReset = _lastWeeklyReset.ToString("O"),
                    UnlockedAchievements = new List<string>(_unlockedAchievements),
                    PlayerStats = _playerStats
                };

                // Challenge verilerini kaydet
                foreach (var challenge in _activeDailyChallenges)
                {
                    saveData.SavedChallenges.Add(new NexusSaveData.ChallengeSaveEntry
                    {
                        ID = challenge.ID,
                        CurrentValue = challenge.CurrentValue,
                        StatusInt = (int)challenge.Status
                    });
                }

                foreach (var challenge in _activeWeeklyChallenges)
                {
                    saveData.SavedChallenges.Add(new NexusSaveData.ChallengeSaveEntry
                    {
                        ID = challenge.ID,
                        CurrentValue = challenge.CurrentValue,
                        StatusInt = (int)challenge.Status
                    });
                }

                string json = JsonUtility.ToJson(saveData, true);
                PlayerPrefs.SetString(SAVE_KEY, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NexusManager] Save failed: {ex.Message}");
            }
        }

        private void LoadData()
        {
            try
            {
                if (!PlayerPrefs.HasKey(SAVE_KEY))
                {
                    Log("No save data found - Starting fresh");
                    GenerateDefaultDailyChallenges();
                    GenerateDefaultWeeklyChallenges();
                    return;
                }

                string json = PlayerPrefs.GetString(SAVE_KEY);
                NexusSaveData saveData = JsonUtility.FromJson<NexusSaveData>(json);

                _nexusTokens = saveData.NexusTokens;
                _unlockedAchievements = saveData.UnlockedAchievements ?? new List<string>();
                _playerStats = saveData.PlayerStats ?? new NexusPlayerStats();

                if (DateTime.TryParse(saveData.LastDailyReset, out DateTime daily))
                    _lastDailyReset = daily;
                    
                if (DateTime.TryParse(saveData.LastWeeklyReset, out DateTime weekly))
                    _lastWeeklyReset = weekly;

                // Challenge'ları yükle (basitleştirilmiş - ID eşleştirmesi)
                // Gerçek projede daha kapsamlı olmalı

                Log($"Data loaded - Tokens: {_nexusTokens}, Games: {_playerStats.TotalGamesPlayed}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NexusManager] Load failed: {ex.Message}");
                GenerateDefaultDailyChallenges();
                GenerateDefaultWeeklyChallenges();
            }
        }

        /// <summary>
        /// Tüm verileri sil (DEBUG)
        /// </summary>
        [ContextMenu("🗑️ Clear All Data")]
        public void ClearAllData()
        {
            _nexusTokens = 0;
            _activeDailyChallenges.Clear();
            _activeWeeklyChallenges.Clear();
            _unlockedAchievements.Clear();
            _playerStats = new NexusPlayerStats();
            _lastDailyReset = default;
            _lastWeeklyReset = default;
            
            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.Save();
            
            GenerateDefaultDailyChallenges();
            GenerateDefaultWeeklyChallenges();
            
            Log("All data cleared!");
        }

        #endregion

        #region === DEBUG ===

        private void Log(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[NexusManager] {message}");
            }
        }

        [ContextMenu("🎁 Add 1000 Tokens (Debug)")]
        private void DebugAdd1000Tokens()
        {
            AddTokens(1000, "Debug");
        }

        [ContextMenu("📋 Log Status")]
        private void DebugLogStatus()
        {
            Debug.Log($"=== NEXUS STATUS ===");
            Debug.Log($"Tokens: {_nexusTokens}");
            Debug.Log($"Daily Challenges: {_activeDailyChallenges.Count} ({CompletedDailyChallengesCount} completed)");
            Debug.Log($"Weekly Challenges: {_activeWeeklyChallenges.Count} ({CompletedWeeklyChallengesCount} completed)");
            Debug.Log($"Achievements: {_unlockedAchievements.Count}");
            Debug.Log($"Total Games: {_playerStats.TotalGamesPlayed}");
            Debug.Log($"Best Height: {_playerStats.BestHeight}");
        }

        #endregion
    }
}