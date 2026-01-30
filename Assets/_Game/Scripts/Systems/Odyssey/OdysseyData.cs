// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Odyssey/OdysseyData.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Odyssey sistemi için veri yapıları ve enum'lar
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;

namespace SparkShot.Systems.Odyssey
{
    #region === ENUMS ===

    /// <summary>
    /// Level türleri
    /// </summary>
    public enum OdysseyLevelType
    {
        Normal = 0,         // Standart yükseklik hedefi
        SpeedRun = 1,       // Zaman sınırlı
        Survival = 2,       // Süre hayatta kal
        ComboChallenge = 3, // Minimum combo gereksinimi
        Collection = 4,     // Belirli miktarda item topla
        NoHit = 5,          // Hiç hasar almadan tamamla
        Boss = 6,           // Boss seviyesi
        Endless = 7         // Sonsuz mod (en yüksek skor)
    }

    /// <summary>
    /// Level durumu
    /// </summary>
    public enum OdysseyLevelStatus
    {
        Locked = 0,
        Unlocked = 1,
        Completed = 2,
        Perfected = 3       // 3 yıldız alındı
    }

    /// <summary>
    /// Galaksi durumu
    /// </summary>
    public enum OdysseyGalaxyStatus
    {
        Locked = 0,
        Unlocked = 1,
        InProgress = 2,
        Completed = 3,
        Perfected = 4       // Tüm levellar 3 yıldız
    }

    /// <summary>
    /// Level zorluk seviyesi
    /// </summary>
    public enum OdysseyDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Expert = 3,
        Master = 4
    }

    /// <summary>
    /// Level modifikatörleri
    /// </summary>
    [Flags]
    public enum OdysseyLevelModifiers
    {
        None = 0,
        FastVoid = 1 << 0,          // Void daha hızlı yükseliyor
        LimitedLaunches = 1 << 1,   // Sınırlı fırlatma hakkı
        NoCheckpoints = 1 << 2,     // Checkpoint yok
        InvertedControls = 1 << 3,  // Ters kontroller
        LowGravity = 1 << 4,        // Düşük yerçekimi
        HighGravity = 1 << 5,       // Yüksek yerçekimi
        DarkMode = 1 << 6,          // Görüş kısıtlı
        MirrorMode = 1 << 7,        // Ayna modu
        DoubleSpeed = 1 << 8,       // Her şey 2x hızlı
        NoBounce = 1 << 9,          // Bouncer gezegenler yok
        OnlyBounce = 1 << 10,       // Sadece bouncer gezegenler
        RandomPlanets = 1 << 11     // Rastgele gezegen türleri
    }

    #endregion

    #region === STAR REQUIREMENTS ===

    /// <summary>
    /// Yıldız kazanma gereksinimleri
    /// </summary>
    [Serializable]
    public class OdysseyStarRequirements
    {
        [Header("1 Yıldız (Tamamlama)")]
        public int Star1_MinHeight;
        public float Star1_MaxTime;         // 0 = sınırsız
        public int Star1_MinCombo;          // 0 = gerek yok
        public int Star1_MinCollectibles;   // 0 = gerek yok

        [Header("2 Yıldız (İyi Performans)")]
        public int Star2_MinHeight;
        public float Star2_MaxTime;
        public int Star2_MinCombo;
        public int Star2_MinCollectibles;

        [Header("3 Yıldız (Mükemmel)")]
        public int Star3_MinHeight;
        public float Star3_MaxTime;
        public int Star3_MinCombo;
        public int Star3_MinCollectibles;

        /// <summary>
        /// Performansa göre yıldız hesapla
        /// </summary>
        public int CalculateStars(int height, float time, int combo, int collectibles)
        {
            // 3 yıldız kontrolü
            if (MeetsRequirement(height, time, combo, collectibles, 3))
                return 3;
            
            // 2 yıldız kontrolü
            if (MeetsRequirement(height, time, combo, collectibles, 2))
                return 2;
            
            // 1 yıldız kontrolü
            if (MeetsRequirement(height, time, combo, collectibles, 1))
                return 1;

            return 0;
        }

        private bool MeetsRequirement(int height, float time, int combo, int collectibles, int starLevel)
        {
            int minHeight, minCombo, minCollect;
            float maxTime;

            switch (starLevel)
            {
                case 3:
                    minHeight = Star3_MinHeight;
                    maxTime = Star3_MaxTime;
                    minCombo = Star3_MinCombo;
                    minCollect = Star3_MinCollectibles;
                    break;
                case 2:
                    minHeight = Star2_MinHeight;
                    maxTime = Star2_MaxTime;
                    minCombo = Star2_MinCombo;
                    minCollect = Star2_MinCollectibles;
                    break;
                default:
                    minHeight = Star1_MinHeight;
                    maxTime = Star1_MaxTime;
                    minCombo = Star1_MinCombo;
                    minCollect = Star1_MinCollectibles;
                    break;
            }

            // Yükseklik kontrolü
            if (height < minHeight) return false;

            // Zaman kontrolü (0 = sınırsız)
            if (maxTime > 0 && time > maxTime) return false;

            // Combo kontrolü
            if (minCombo > 0 && combo < minCombo) return false;

            // Collectible kontrolü
            if (minCollect > 0 && collectibles < minCollect) return false;

            return true;
        }

        /// <summary>
        /// Varsayılan gereksinimler oluştur
        /// </summary>
        public static OdysseyStarRequirements CreateDefault(int baseHeight, OdysseyDifficulty difficulty)
        {
            float diffMult = difficulty switch
            {
                OdysseyDifficulty.Easy => 0.7f,
                OdysseyDifficulty.Normal => 1f,
                OdysseyDifficulty.Hard => 1.3f,
                OdysseyDifficulty.Expert => 1.6f,
                OdysseyDifficulty.Master => 2f,
                _ => 1f
            };

            return new OdysseyStarRequirements
            {
                Star1_MinHeight = Mathf.RoundToInt(baseHeight * 0.6f * diffMult),
                Star1_MaxTime = 0, // Sınırsız
                Star1_MinCombo = 0,
                Star1_MinCollectibles = 0,

                Star2_MinHeight = Mathf.RoundToInt(baseHeight * 0.85f * diffMult),
                Star2_MaxTime = 120f,
                Star2_MinCombo = 3,
                Star2_MinCollectibles = 50,

                Star3_MinHeight = Mathf.RoundToInt(baseHeight * diffMult),
                Star3_MaxTime = 90f,
                Star3_MinCombo = 5,
                Star3_MinCollectibles = 100
            };
        }
    }

    #endregion

    #region === REWARDS ===

    /// <summary>
    /// Level tamamlama ödülleri
    /// </summary>
    [Serializable]
    public class OdysseyLevelRewards
    {
        [Header("StarDust Ödülleri")]
        public int StarDust_1Star = 50;
        public int StarDust_2Star = 100;
        public int StarDust_3Star = 200;

        [Header("Nexus Token Ödülleri")]
        public int NexusTokens_1Star = 0;
        public int NexusTokens_2Star = 10;
        public int NexusTokens_3Star = 25;

        [Header("İlk Tamamlama Bonusu")]
        public int FirstCompletionBonus = 100;
        public int FirstPerfectBonus = 500;  // İlk 3 yıldız

        [Header("Özel Ödüller")]
        public string SpecialRewardID;       // Spark, skin vb.
        public int RequiredStarsForSpecial = 3;

        /// <summary>
        /// Yıldız sayısına göre ödül hesapla
        /// </summary>
        public (int starDust, int nexusTokens) GetRewards(int stars, bool isFirstCompletion, bool isFirstPerfect)
        {
            int sd = 0;
            int nt = 0;

            switch (stars)
            {
                case 1:
                    sd = StarDust_1Star;
                    nt = NexusTokens_1Star;
                    break;
                case 2:
                    sd = StarDust_2Star;
                    nt = NexusTokens_2Star;
                    break;
                case 3:
                    sd = StarDust_3Star;
                    nt = NexusTokens_3Star;
                    break;
            }

            if (isFirstCompletion)
            {
                sd += FirstCompletionBonus;
            }

            if (isFirstPerfect && stars == 3)
            {
                sd += FirstPerfectBonus;
            }

            return (sd, nt);
        }
    }

    #endregion

    #region === LEVEL DATA ===

    /// <summary>
    /// Tek bir level'ın tüm verileri
    /// </summary>
    [Serializable]
    public class OdysseyLevelData
    {
        [Header("=== KİMLİK ===")]
        public string ID;
        public string DisplayName;
        [TextArea(2, 4)]
        public string Description;
        public int LevelIndex;              // Galaksi içindeki sıra (0'dan başlar)
        public Sprite Thumbnail;

        [Header("=== TÜR VE ZORLUK ===")]
        public OdysseyLevelType LevelType;
        public OdysseyDifficulty Difficulty;
        public OdysseyLevelModifiers Modifiers;

        [Header("=== HEDEFLER ===")]
        public int TargetHeight = 100;
        public float TimeLimit = 0;         // 0 = sınırsız
        public int TargetCombo = 0;
        public int TargetCollectibles = 0;

        [Header("=== YILDIZ GEREKSİNİMLERİ ===")]
        public OdysseyStarRequirements StarRequirements;

        [Header("=== ÖDÜLLER ===")]
        public OdysseyLevelRewards Rewards;

        [Header("=== LEVEL AYARLARI ===")]
        public float VoidSpeedMultiplier = 1f;
        public float GravityMultiplier = 1f;
        public float PlanetDensity = 1f;
        public float SpecialPlanetChance = 0.2f;

        [Header("=== HİKAYE ===")]
        public bool HasIntroDialogue;
        public bool HasOutroDialogue;
        public string IntroDialogueID;
        public string OutroDialogueID;

        [Header("=== RUNTIME (Serialize Edilmez) ===")]
        [NonSerialized] public OdysseyLevelStatus Status;
        [NonSerialized] public int BestStars;
        [NonSerialized] public int BestHeight;
        [NonSerialized] public float BestTime;
        [NonSerialized] public int AttemptCount;

        // === PROPERTIES ===
        public bool IsLocked => Status == OdysseyLevelStatus.Locked;
        public bool IsCompleted => Status >= OdysseyLevelStatus.Completed;
        public bool IsPerfected => BestStars >= 3;
        public bool IsBossLevel => LevelType == OdysseyLevelType.Boss;
        public bool HasTimeLimit => TimeLimit > 0;

        // === CONSTRUCTOR ===
        public OdysseyLevelData()
        {
            ID = "level_" + Guid.NewGuid().ToString().Substring(0, 6);
            StarRequirements = new OdysseyStarRequirements();
            Rewards = new OdysseyLevelRewards();
            Status = OdysseyLevelStatus.Locked;
        }

        public OdysseyLevelData(string id, string name, int index, OdysseyLevelType type, 
            OdysseyDifficulty difficulty, int targetHeight)
        {
            ID = id;
            DisplayName = name;
            LevelIndex = index;
            LevelType = type;
            Difficulty = difficulty;
            TargetHeight = targetHeight;
            
            StarRequirements = OdysseyStarRequirements.CreateDefault(targetHeight, difficulty);
            Rewards = new OdysseyLevelRewards();
            Status = index == 0 ? OdysseyLevelStatus.Unlocked : OdysseyLevelStatus.Locked;
        }

        /// <summary>
        /// Level klonla (runtime değerleri hariç)
        /// </summary>
        public OdysseyLevelData Clone()
        {
            return new OdysseyLevelData
            {
                ID = this.ID,
                DisplayName = this.DisplayName,
                Description = this.Description,
                LevelIndex = this.LevelIndex,
                Thumbnail = this.Thumbnail,
                LevelType = this.LevelType,
                Difficulty = this.Difficulty,
                Modifiers = this.Modifiers,
                TargetHeight = this.TargetHeight,
                TimeLimit = this.TimeLimit,
                TargetCombo = this.TargetCombo,
                TargetCollectibles = this.TargetCollectibles,
                StarRequirements = this.StarRequirements,
                Rewards = this.Rewards,
                VoidSpeedMultiplier = this.VoidSpeedMultiplier,
                GravityMultiplier = this.GravityMultiplier,
                PlanetDensity = this.PlanetDensity,
                SpecialPlanetChance = this.SpecialPlanetChance,
                HasIntroDialogue = this.HasIntroDialogue,
                HasOutroDialogue = this.HasOutroDialogue,
                IntroDialogueID = this.IntroDialogueID,
                OutroDialogueID = this.OutroDialogueID,
                Status = OdysseyLevelStatus.Locked
            };
        }
    }

    #endregion

    #region === GALAXY DATA ===

    /// <summary>
    /// Galaksi (Dünya) verileri
    /// </summary>
    [Serializable]
    public class OdysseyGalaxyData
    {
        [Header("=== KİMLİK ===")]
        public string ID;
        public string DisplayName;
        [TextArea(2, 4)]
        public string Description;
        public int GalaxyIndex;             // Sıra numarası
        public Sprite Icon;
        public Sprite Background;

        [Header("=== GÖRSEL TEMA ===")]
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color BackgroundGradientStart;
        public Color BackgroundGradientEnd;
        public string ThemeMusicID;

        [Header("=== KİLİT AÇMA ===")]
        public int RequiredStarsToUnlock;   // Önceki galaksilerden toplam yıldız
        public string RequiredGalaxyID;     // Hangi galaksi tamamlanmalı (boşsa ilk galaksi)

        [Header("=== LEVELLAR ===")]
        public List<OdysseyLevelData> Levels = new List<OdysseyLevelData>();

        [Header("=== ÖZEL ÖDÜL ===")]
        public string CompletionRewardID;   // Galaksi tamamlama ödülü (Spark vb.)
        public int CompletionBonusStarDust = 1000;
        public int CompletionBonusTokens = 100;

        [Header("=== HİKAYE ===")]
        public bool HasIntroStory;
        public bool HasOutroStory;
        public string StoryChapterID;

        // === RUNTIME ===
        [NonSerialized] public OdysseyGalaxyStatus Status;

        // === PROPERTIES ===
        public bool IsLocked => Status == OdysseyGalaxyStatus.Locked;
        public bool IsCompleted => Status >= OdysseyGalaxyStatus.Completed;
        public int LevelCount => Levels?.Count ?? 0;
        public int MaxPossibleStars => LevelCount * 3;

        public int CompletedLevelCount
        {
            get
            {
                if (Levels == null) return 0;
                int count = 0;
                foreach (var level in Levels)
                {
                    if (level.IsCompleted) count++;
                }
                return count;
            }
        }

        public int TotalStarsEarned
        {
            get
            {
                if (Levels == null) return 0;
                int stars = 0;
                foreach (var level in Levels)
                {
                    stars += level.BestStars;
                }
                return stars;
            }
        }

        public float CompletionPercentage => LevelCount > 0 ? (float)CompletedLevelCount / LevelCount * 100f : 0f;

        // === CONSTRUCTOR ===
        public OdysseyGalaxyData()
        {
            ID = "galaxy_" + Guid.NewGuid().ToString().Substring(0, 6);
            Levels = new List<OdysseyLevelData>();
            Status = OdysseyGalaxyStatus.Locked;
        }

        public OdysseyGalaxyData(string id, string name, int index, Color primary, Color secondary)
        {
            ID = id;
            DisplayName = name;
            GalaxyIndex = index;
            PrimaryColor = primary;
            SecondaryColor = secondary;
            BackgroundGradientStart = primary * 0.3f;
            BackgroundGradientEnd = secondary * 0.1f;
            Levels = new List<OdysseyLevelData>();
            Status = index == 0 ? OdysseyGalaxyStatus.Unlocked : OdysseyGalaxyStatus.Locked;
        }

        /// <summary>
        /// Belirli indexdeki level'ı al
        /// </summary>
        public OdysseyLevelData GetLevel(int index)
        {
            if (Levels == null || index < 0 || index >= Levels.Count)
                return null;
            return Levels[index];
        }

        /// <summary>
        /// ID ile level bul
        /// </summary>
        public OdysseyLevelData GetLevelByID(string levelID)
        {
            return Levels?.Find(l => l.ID == levelID);
        }
    }

    #endregion

    #region === SAVE DATA ===

    /// <summary>
    /// Odyssey save verisi
    /// </summary>
    [Serializable]
    public class OdysseySaveData
    {
        public List<GalaxySaveEntry> Galaxies = new List<GalaxySaveEntry>();
        public string LastPlayedGalaxyID;
        public string LastPlayedLevelID;
        public int TotalStarsEarned;
        public int TotalLevelsCompleted;

        [Serializable]
        public class GalaxySaveEntry
        {
            public string GalaxyID;
            public int StatusInt;
            public List<LevelSaveEntry> Levels = new List<LevelSaveEntry>();
        }

        [Serializable]
        public class LevelSaveEntry
        {
            public string LevelID;
            public int StatusInt;
            public int BestStars;
            public int BestHeight;
            public float BestTime;
            public int AttemptCount;
        }
    }

    #endregion

    #region === DIALOGUE DATA ===

    /// <summary>
    /// Hikaye diyaloğu
    /// </summary>
    [Serializable]
    public class OdysseyDialogue
    {
        public string DialogueID;
        public List<DialogueLine> Lines = new List<DialogueLine>();

        [Serializable]
        public class DialogueLine
        {
            public string CharacterName;
            public Sprite CharacterPortrait;
            [TextArea(2, 5)]
            public string Text;
            public float DisplayDuration;    // 0 = manual advance
            public AudioClip VoiceClip;
        }
    }

    #endregion
}