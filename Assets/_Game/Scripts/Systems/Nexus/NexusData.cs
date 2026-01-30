// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Nexus/NexusData.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Nexus sistemi için veri yapıları ve enum'lar
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;

namespace SparkShot.Systems.Nexus
{
    #region === ENUMS ===

    /// <summary>
    /// Görev kategorileri
    /// </summary>
    public enum NexusChallengeCategory
    {
        Daily = 0,
        Weekly = 1,
        Seasonal = 2,
        Special = 3,
        Achievement = 4
    }

    /// <summary>
    /// Görev türleri - Neyi takip ediyoruz
    /// </summary>
    public enum NexusChallengeTrackType
    {
        ReachHeight = 0,          // Belirli yüksekliğe ulaş
        CollectStarDust = 1,      // StarDust topla
        AchieveCombo = 2,         // Combo yap
        CompleteLaunches = 3,     // Fırlatma yap
        SurviveTime = 4,          // Süre hayatta kal
        DefeatVoid = 5,           // Void'dan kaç
        PerfectLaunches = 6,      // Perfect launch yap
        PlayGames = 7,            // Oyun oyna
        UseCharacter = 8,         // Belirli karakterle oyna
        RicochetCount = 9,        // Ricochet yap
        VisitPlanets = 10         // Gezegen ziyaret et
    }

    /// <summary>
    /// Liderlik tablosu türleri
    /// </summary>
    public enum LeaderboardType
    {
        HighScore = 0,
        MaxHeight = 1,
        TotalStarDust = 2,
        LongestCombo = 3,
        Weekly = 4
    }

    /// <summary>
    /// Görev durumu
    /// </summary>
    public enum ChallengeStatus
    {
        Locked = 0,
        Active = 1,
        Completed = 2,
        Claimed = 3
    }

    #endregion

    #region === CHALLENGE DATA ===

    /// <summary>
    /// Tek bir görevin tüm verileri
    /// </summary>
    [Serializable]
    public class NexusChallengeData
    {
        [Header("=== KİMLİK ===")]
        public string ID;
        public string DisplayName;
        [TextArea(2, 4)]
        public string Description;
        public Sprite Icon;

        [Header("=== KATEGORİ ===")]
        public NexusChallengeCategory Category;
        public NexusChallengeTrackType TrackType;

        [Header("=== HEDEF ===")]
        public int TargetValue;
        public int CurrentValue;

        [Header("=== ÖDÜL ===")]
        public int RewardTokens;
        public string BonusRewardID; // Ekstra ödül (skin, efekt vb.)

        [Header("=== DURUM ===")]
        public ChallengeStatus Status;
        public DateTime? CompletedAt;
        public DateTime? ClaimedAt;

        // === PROPERTIES ===
        public bool IsCompleted => CurrentValue >= TargetValue;
        public bool IsClaimed => Status == ChallengeStatus.Claimed;
        public bool CanClaim => IsCompleted && Status == ChallengeStatus.Completed;
        public float Progress => TargetValue > 0 ? Mathf.Clamp01((float)CurrentValue / TargetValue) : 0f;

        // === CONSTRUCTOR ===
        public NexusChallengeData()
        {
            ID = Guid.NewGuid().ToString().Substring(0, 8);
            Status = ChallengeStatus.Active;
            CurrentValue = 0;
        }

        public NexusChallengeData(string id, string name, string desc, 
            NexusChallengeCategory category, NexusChallengeTrackType trackType, 
            int target, int reward)
        {
            ID = id;
            DisplayName = name;
            Description = desc;
            Category = category;
            TrackType = trackType;
            TargetValue = target;
            RewardTokens = reward;
            Status = ChallengeStatus.Active;
            CurrentValue = 0;
        }

        // === METHODS ===
        public void UpdateProgress(int value, bool isMaxValue = false)
        {
            if (Status == ChallengeStatus.Claimed) return;

            if (isMaxValue)
            {
                CurrentValue = Mathf.Max(CurrentValue, value);
            }
            else
            {
                CurrentValue += value;
            }

            if (IsCompleted && Status == ChallengeStatus.Active)
            {
                Status = ChallengeStatus.Completed;
                CompletedAt = DateTime.UtcNow;
            }
        }

        public bool TryClaim(out int reward)
        {
            reward = 0;
            if (!CanClaim) return false;

            reward = RewardTokens;
            Status = ChallengeStatus.Claimed;
            ClaimedAt = DateTime.UtcNow;
            return true;
        }

        public void Reset()
        {
            CurrentValue = 0;
            Status = ChallengeStatus.Active;
            CompletedAt = null;
            ClaimedAt = null;
        }

        public NexusChallengeData Clone()
        {
            return new NexusChallengeData
            {
                ID = this.ID + "_" + DateTime.UtcNow.Ticks,
                DisplayName = this.DisplayName,
                Description = this.Description,
                Icon = this.Icon,
                Category = this.Category,
                TrackType = this.TrackType,
                TargetValue = this.TargetValue,
                CurrentValue = 0,
                RewardTokens = this.RewardTokens,
                BonusRewardID = this.BonusRewardID,
                Status = ChallengeStatus.Active
            };
        }
    }

    #endregion

    #region === ACHIEVEMENT DATA ===

    /// <summary>
    /// Achievement verisi
    /// </summary>
    [Serializable]
    public class NexusAchievementData
    {
        public string ID;
        public string DisplayName;
        [TextArea(2, 3)]
        public string Description;
        public Sprite Icon;
        public int RewardTokens;
        public bool IsUnlocked;
        public DateTime? UnlockedAt;

        // Hidden achievement desteği
        public bool IsHidden;
        public string HiddenDescription;
    }

    #endregion

    #region === PLAYER STATS ===

    /// <summary>
    /// Oyuncu istatistikleri - Görevler için takip
    /// </summary>
    [Serializable]
    public class NexusPlayerStats
    {
        // Lifetime stats
        public int TotalGamesPlayed;
        public int TotalStarDustCollected;
        public int TotalLaunches;
        public int TotalPerfectLaunches;
        public int TotalRicochets;
        public int TotalPlanetsVisited;
        public float TotalPlayTime;

        // Best records
        public int BestHeight;
        public int BestCombo;
        public int BestScore;
        public float LongestSurvivalTime;

        // Session stats (her oyun sonrası sıfırlanır)
        public int SessionHeight;
        public int SessionStarDust;
        public int SessionCombo;
        public int SessionLaunches;
        public int SessionPerfectLaunches;
        public int SessionRicochets;
        public int SessionPlanetsVisited;
        public float SessionTime;

        public void ResetSession()
        {
            SessionHeight = 0;
            SessionStarDust = 0;
            SessionCombo = 0;
            SessionLaunches = 0;
            SessionPerfectLaunches = 0;
            SessionRicochets = 0;
            SessionPlanetsVisited = 0;
            SessionTime = 0f;
        }

        public void CommitSession()
        {
            TotalGamesPlayed++;
            TotalStarDustCollected += SessionStarDust;
            TotalLaunches += SessionLaunches;
            TotalPerfectLaunches += SessionPerfectLaunches;
            TotalRicochets += SessionRicochets;
            TotalPlanetsVisited += SessionPlanetsVisited;
            TotalPlayTime += SessionTime;

            BestHeight = Mathf.Max(BestHeight, SessionHeight);
            BestCombo = Mathf.Max(BestCombo, SessionCombo);
            LongestSurvivalTime = Mathf.Max(LongestSurvivalTime, SessionTime);
        }
    }

    #endregion

    #region === SAVE DATA ===

    /// <summary>
    /// Nexus save verisi
    /// </summary>
    [Serializable]
    public class NexusSaveData
    {
        public int NexusTokens;
        public string LastDailyReset;
        public string LastWeeklyReset;
        public List<ChallengeSaveEntry> SavedChallenges = new List<ChallengeSaveEntry>();
        public List<string> UnlockedAchievements = new List<string>();
        public NexusPlayerStats PlayerStats = new NexusPlayerStats();

        [Serializable]
        public class ChallengeSaveEntry
        {
            public string ID;
            public int CurrentValue;
            public int StatusInt;
        }
    }

    #endregion
}