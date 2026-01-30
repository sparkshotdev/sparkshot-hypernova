// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Nexus/NexusEvents.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Nexus sistemi için tüm event tanımlamaları
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems.Nexus
{
    #region === TOKEN EVENTS ===

    /// <summary>
    /// Token miktarı değiştiğinde
    /// </summary>
    public class NexusTokensChangedEvent : GameEvent
    {
        public int PreviousAmount { get; private set; }
        public int NewAmount { get; private set; }
        public int Delta { get; private set; }
        public string Reason { get; private set; }

        public NexusTokensChangedEvent(int previous, int newAmount, string reason = "")
        {
            PreviousAmount = previous;
            NewAmount = newAmount;
            Delta = newAmount - previous;
            Reason = reason;
        }
    }

    #endregion

    #region === CHALLENGE EVENTS ===

    /// <summary>
    /// Görev ilerlemesi güncellendiğinde
    /// </summary>
    public class ChallengeProgressUpdatedEvent : GameEvent
    {
        public string ChallengeID { get; private set; }
        public int CurrentValue { get; private set; }
        public int TargetValue { get; private set; }
        public float ProgressNormalized { get; private set; }

        public ChallengeProgressUpdatedEvent(string id, int current, int target)
        {
            ChallengeID = id;
            CurrentValue = current;
            TargetValue = target;
            ProgressNormalized = target > 0 ? Mathf.Clamp01((float)current / target) : 0f;
        }
    }

    /// <summary>
    /// Görev tamamlandığında
    /// </summary>
    public class ChallengeCompletedEvent : GameEvent
    {
        public string ChallengeID { get; private set; }
        public string ChallengeName { get; private set; }
        public int RewardTokens { get; private set; }
        public NexusChallengeCategory Category { get; private set; }

        public ChallengeCompletedEvent(string id, string name, int reward, NexusChallengeCategory category)
        {
            ChallengeID = id;
            ChallengeName = name;
            RewardTokens = reward;
            Category = category;
        }
    }

    /// <summary>
    /// Görev ödülü claim edildiğinde
    /// </summary>
    public class ChallengeRewardClaimedEvent : GameEvent
    {
        public string ChallengeID { get; private set; }
        public int TokensAwarded { get; private set; }

        public ChallengeRewardClaimedEvent(string id, int tokens)
        {
            ChallengeID = id;
            TokensAwarded = tokens;
        }
    }

    /// <summary>
    /// Günlük görevler sıfırlandığında
    /// </summary>
    public class DailyChallengesResetEvent : GameEvent
    {
        public int NewChallengeCount { get; private set; }
        public System.DateTime ResetTime { get; private set; }

        public DailyChallengesResetEvent(int count)
        {
            NewChallengeCount = count;
            ResetTime = System.DateTime.UtcNow;
        }
    }

    #endregion

    #region === ACHIEVEMENT EVENTS ===

    /// <summary>
    /// Achievement açıldığında
    /// </summary>
    public class AchievementUnlockedEvent : GameEvent
    {
        public string AchievementID { get; private set; }
        public string AchievementName { get; private set; }
        public int RewardTokens { get; private set; }

        public AchievementUnlockedEvent(string id, string name, int reward)
        {
            AchievementID = id;
            AchievementName = name;
            RewardTokens = reward;
        }
    }

    #endregion

    #region === LEADERBOARD EVENTS ===

    /// <summary>
    /// Liderlik tablosu güncellendiğinde
    /// </summary>
    public class LeaderboardUpdatedEvent : GameEvent
    {
        public LeaderboardType BoardType { get; private set; }
        public int PlayerRank { get; private set; }
        public int PlayerScore { get; private set; }

        public LeaderboardUpdatedEvent(LeaderboardType type, int rank, int score)
        {
            BoardType = type;
            PlayerRank = rank;
            PlayerScore = score;
        }
    }

    #endregion
}