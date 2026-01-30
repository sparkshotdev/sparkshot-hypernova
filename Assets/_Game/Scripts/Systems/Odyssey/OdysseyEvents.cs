// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Odyssey/OdysseyEvents.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Odyssey (Hikaye Modu) için tüm event tanımlamaları
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems.Odyssey
{
    #region === GALAXY EVENTS ===

    /// <summary>
    /// Yeni galaksi açıldığında
    /// </summary>
    public class GalaxyUnlockedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string GalaxyName { get; private set; }
        public int GalaxyIndex { get; private set; }

        public GalaxyUnlockedEvent(string id, string name, int index)
        {
            GalaxyID = id;
            GalaxyName = name;
            GalaxyIndex = index;
        }
    }

    /// <summary>
    /// Galaksi tamamen tamamlandığında (tüm levellar bittiğinde)
    /// </summary>
    public class GalaxyCompletedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string GalaxyName { get; private set; }
        public int TotalStars { get; private set; }
        public int MaxPossibleStars { get; private set; }

        public GalaxyCompletedEvent(string id, string name, int stars, int maxStars)
        {
            GalaxyID = id;
            GalaxyName = name;
            TotalStars = stars;
            MaxPossibleStars = maxStars;
        }
    }

    /// <summary>
    /// Galaksi seçildiğinde
    /// </summary>
    public class GalaxySelectedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public OdysseyGalaxyData GalaxyData { get; private set; }

        public GalaxySelectedEvent(string id, OdysseyGalaxyData data)
        {
            GalaxyID = id;
            GalaxyData = data;
        }
    }

    #endregion

    #region === LEVEL EVENTS ===

    /// <summary>
    /// Level seçildiğinde
    /// </summary>
    public class OdysseyLevelSelectedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string LevelID { get; private set; }
        public OdysseyLevelData LevelData { get; private set; }

        public OdysseyLevelSelectedEvent(string galaxyID, string levelID, OdysseyLevelData data)
        {
            GalaxyID = galaxyID;
            LevelID = levelID;
            LevelData = data;
        }
    }

    /// <summary>
    /// Level başladığında
    /// </summary>
    public class OdysseyLevelStartedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string LevelID { get; private set; }
        public OdysseyLevelType LevelType { get; private set; }

        public OdysseyLevelStartedEvent(string galaxyID, string levelID, OdysseyLevelType type)
        {
            GalaxyID = galaxyID;
            LevelID = levelID;
            LevelType = type;
        }
    }

    /// <summary>
    /// Level tamamlandığında
    /// </summary>
    public class OdysseyLevelCompletedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string LevelID { get; private set; }
        public int StarsEarned { get; private set; }
        public int PreviousStars { get; private set; }
        public bool IsNewRecord { get; private set; }
        public OdysseyLevelRewards Rewards { get; private set; }

        public OdysseyLevelCompletedEvent(string galaxyID, string levelID, int stars, 
            int previousStars, bool isNewRecord, OdysseyLevelRewards rewards)
        {
            GalaxyID = galaxyID;
            LevelID = levelID;
            StarsEarned = stars;
            PreviousStars = previousStars;
            IsNewRecord = isNewRecord;
            Rewards = rewards;
        }
    }

    /// <summary>
    /// Level başarısız olduğunda
    /// </summary>
    public class OdysseyLevelFailedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string LevelID { get; private set; }
        public string FailReason { get; private set; }
        public float ProgressAchieved { get; private set; }

        public OdysseyLevelFailedEvent(string galaxyID, string levelID, string reason, float progress)
        {
            GalaxyID = galaxyID;
            LevelID = levelID;
            FailReason = reason;
            ProgressAchieved = progress;
        }
    }

    /// <summary>
    /// Yeni level açıldığında
    /// </summary>
    public class OdysseyLevelUnlockedEvent : GameEvent
    {
        public string GalaxyID { get; private set; }
        public string LevelID { get; private set; }
        public int LevelIndex { get; private set; }

        public OdysseyLevelUnlockedEvent(string galaxyID, string levelID, int index)
        {
            GalaxyID = galaxyID;
            LevelID = levelID;
            LevelIndex = index;
        }
    }

    #endregion

    #region === PROGRESS EVENTS ===

    /// <summary>
    /// Odyssey genel ilerleme güncellendiğinde
    /// </summary>
    public class OdysseyProgressUpdatedEvent : GameEvent
    {
        public int TotalStars { get; private set; }
        public int TotalLevelsCompleted { get; private set; }
        public int TotalLevels { get; private set; }
        public float CompletionPercentage { get; private set; }

        public OdysseyProgressUpdatedEvent(int stars, int completed, int total)
        {
            TotalStars = stars;
            TotalLevelsCompleted = completed;
            TotalLevels = total;
            CompletionPercentage = total > 0 ? (float)completed / total * 100f : 0f;
        }
    }

    /// <summary>
    /// Yıldız milestone'u ulaşıldığında
    /// </summary>
    public class StarMilestoneReachedEvent : GameEvent
    {
        public int MilestoneStars { get; private set; }
        public string RewardID { get; private set; }
        public string RewardDescription { get; private set; }

        public StarMilestoneReachedEvent(int stars, string rewardID, string desc)
        {
            MilestoneStars = stars;
            RewardID = rewardID;
            RewardDescription = desc;
        }
    }

    #endregion

    #region === STORY EVENTS ===

    /// <summary>
    /// Hikaye dialogu gösterildiğinde
    /// </summary>
    public class StoryDialogueEvent : GameEvent
    {
        public string DialogueID { get; private set; }
        public string CharacterName { get; private set; }
        public string DialogueText { get; private set; }
        public Sprite CharacterPortrait { get; private set; }

        public StoryDialogueEvent(string id, string character, string text, Sprite portrait = null)
        {
            DialogueID = id;
            CharacterName = character;
            DialogueText = text;
            CharacterPortrait = portrait;
        }
    }

    /// <summary>
    /// Hikaye bölümü tamamlandığında
    /// </summary>
    public class StoryChapterCompletedEvent : GameEvent
    {
        public int ChapterIndex { get; private set; }
        public string ChapterName { get; private set; }

        public StoryChapterCompletedEvent(int index, string name)
        {
            ChapterIndex = index;
            ChapterName = name;
        }
    }

    #endregion
}