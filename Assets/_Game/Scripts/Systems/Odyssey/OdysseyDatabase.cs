// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Odyssey/OdysseyDatabase.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Tüm galaksi ve level şablonlarını tutan ScriptableObject
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections.Generic;
using System;

namespace SparkShot.Systems.Odyssey
{
    [CreateAssetMenu(fileName = "OdysseyDatabase", menuName = "SparkShot/Odyssey/Database")]
    public class OdysseyDatabase : ScriptableObject
    {
        [Header("=== GALAKSİLER ===")]
        [SerializeField] private List<OdysseyGalaxyData> _galaxies = new List<OdysseyGalaxyData>();

        [Header("=== YILDIZ MİLESTONE ÖDÜLLERİ ===")]
        [SerializeField] private List<StarMilestone> _starMilestones = new List<StarMilestone>();

        [Header("=== DİYALOGLAR ===")]
        [SerializeField] private List<OdysseyDialogue> _dialogues = new List<OdysseyDialogue>();

        [Header("=== GENEL AYARLAR ===")]
        [SerializeField] private int _levelsPerGalaxy = 10;

        // === PROPERTIES ===
        public IReadOnlyList<OdysseyGalaxyData> Galaxies => _galaxies;
        public IReadOnlyList<StarMilestone> StarMilestones => _starMilestones;
        public int GalaxyCount => _galaxies.Count;
        public int TotalLevelCount => _galaxies.Count * _levelsPerGalaxy;
        public int MaxPossibleStars => TotalLevelCount * 3;

        /// <summary>
        /// ID ile galaksi bul
        /// </summary>
        public OdysseyGalaxyData GetGalaxy(string galaxyID)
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

        /// <summary>
        /// Level bul (galaksi ID + level ID)
        /// </summary>
        public OdysseyLevelData GetLevel(string galaxyID, string levelID)
        {
            var galaxy = GetGalaxy(galaxyID);
            return galaxy?.GetLevelByID(levelID);
        }

        /// <summary>
        /// Diyalog bul
        /// </summary>
        public OdysseyDialogue GetDialogue(string dialogueID)
        {
            return _dialogues.Find(d => d.DialogueID == dialogueID);
        }

        /// <summary>
        /// Belirli yıldız sayısı için milestone kontrol
        /// </summary>
        public StarMilestone CheckMilestone(int totalStars)
        {
            foreach (var milestone in _starMilestones)
            {
                if (milestone.RequiredStars == totalStars && !milestone.IsClaimed)
                {
                    return milestone;
                }
            }
            return null;
        }

#if UNITY_EDITOR
        [ContextMenu("🌌 Generate Default Galaxies")]
        public void GenerateDefaultGalaxies()
        {
            _galaxies.Clear();
            _starMilestones.Clear();

            // === GALAKSİ 1: NOVA CRADLE ===
            var novaCradle = new OdysseyGalaxyData(
                "galaxy_nova_cradle", "Nova Cradle", 0,
                new Color(0.2f, 0.6f, 1f), new Color(0.4f, 0.8f, 1f));
            novaCradle.Description = "The birthplace of Sparks. A calm nebula where young stars learn to fly.";
            novaCradle.RequiredStarsToUnlock = 0;
            novaCradle.Status = OdysseyGalaxyStatus.Unlocked;
            novaCradle.CompletionRewardID = "spark_nebula";
            GenerateLevelsForGalaxy(novaCradle, OdysseyDifficulty.Easy, 50);
            _galaxies.Add(novaCradle);

            // === GALAKSİ 2: VOID EXPANSE ===
            var voidExpanse = new OdysseyGalaxyData(
                "galaxy_void_expanse", "Void Expanse", 1,
                new Color(0.3f, 0.1f, 0.4f), new Color(0.5f, 0.2f, 0.6f));
            voidExpanse.Description = "The edge of darkness. Here, the Void is stronger and more relentless.";
            voidExpanse.RequiredStarsToUnlock = 15;
            voidExpanse.RequiredGalaxyID = "galaxy_nova_cradle";
            voidExpanse.CompletionRewardID = "spark_umbra";
            GenerateLevelsForGalaxy(voidExpanse, OdysseyDifficulty.Normal, 75);
            _galaxies.Add(voidExpanse);

            // === GALAKSİ 3: STELLAR STORM ===
            var stellarStorm = new OdysseyGalaxyData(
                "galaxy_stellar_storm", "Stellar Storm", 2,
                new Color(1f, 0.5f, 0.2f), new Color(1f, 0.7f, 0.3f));
            stellarStorm.Description = "A violent region where dying stars create chaotic gravitational fields.";
            stellarStorm.RequiredStarsToUnlock = 35;
            stellarStorm.RequiredGalaxyID = "galaxy_void_expanse";
            GenerateLevelsForGalaxy(stellarStorm, OdysseyDifficulty.Hard, 100);
            _galaxies.Add(stellarStorm);

            // === GALAKSİ 4: COSMIC ABYSS ===
            var cosmicAbyss = new OdysseyGalaxyData(
                "galaxy_cosmic_abyss", "Cosmic Abyss", 3,
                new Color(0.1f, 0.1f, 0.3f), new Color(0.2f, 0.1f, 0.4f));
            cosmicAbyss.Description = "The darkest region of space. Only the most skilled Sparks dare enter.";
            cosmicAbyss.RequiredStarsToUnlock = 60;
            cosmicAbyss.RequiredGalaxyID = "galaxy_stellar_storm";
            GenerateLevelsForGalaxy(cosmicAbyss, OdysseyDifficulty.Expert, 150);
            _galaxies.Add(cosmicAbyss);

            // === GALAKSİ 5: HYPERNOVA CORE ===
            var hypernovaCore = new OdysseyGalaxyData(
                "galaxy_hypernova_core", "Hypernova Core", 4,
                new Color(1f, 0.9f, 0.5f), new Color(1f, 1f, 0.8f));
            hypernovaCore.Description = "The heart of a Hypernova. The ultimate challenge awaits those who reach this legendary place.";
            hypernovaCore.RequiredStarsToUnlock = 100;
            hypernovaCore.RequiredGalaxyID = "galaxy_cosmic_abyss";
            hypernovaCore.CompletionRewardID = "spark_hypernova";
            hypernovaCore.CompletionBonusStarDust = 10000;
            hypernovaCore.CompletionBonusTokens = 1000;
            GenerateLevelsForGalaxy(hypernovaCore, OdysseyDifficulty.Master, 200);
            _galaxies.Add(hypernovaCore);

            // === YILDIZ MİLESTONE'LARI ===
            _starMilestones.Add(new StarMilestone(10, 500, "10 Star Pioneer"));
            _starMilestones.Add(new StarMilestone(25, 1000, "25 Star Explorer"));
            _starMilestones.Add(new StarMilestone(50, 2500, "50 Star Voyager"));
            _starMilestones.Add(new StarMilestone(75, 5000, "75 Star Master"));
            _starMilestones.Add(new StarMilestone(100, 10000, "100 Star Legend"));
            _starMilestones.Add(new StarMilestone(150, 25000, "150 Star Champion", "spark_golden_trail"));

            Debug.Log($"[OdysseyDatabase] Generated {_galaxies.Count} galaxies with {TotalLevelCount} total levels");

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        private void GenerateLevelsForGalaxy(OdysseyGalaxyData galaxy, OdysseyDifficulty baseDifficulty, int baseHeight)
        {
            galaxy.Levels.Clear();

            string[] levelNames = new string[]
            {
                "First Steps", "Rising Star", "Cloud Walker", "Orbit Master", "Speed Demon",
                "Combo King", "Void Dancer", "Star Collector", "The Gauntlet", "Final Frontier"
            };

            for (int i = 0; i < _levelsPerGalaxy; i++)
            {
                // Level türü belirle
                OdysseyLevelType levelType = i switch
                {
                    4 => OdysseyLevelType.SpeedRun,
                    5 => OdysseyLevelType.ComboChallenge,
                    7 => OdysseyLevelType.Collection,
                    9 => OdysseyLevelType.Boss,
                    _ => OdysseyLevelType.Normal
                };

                // Zorluk kademeli artar
                OdysseyDifficulty difficulty = (OdysseyDifficulty)Mathf.Min(
                    (int)baseDifficulty + (i / 4), 
                    (int)OdysseyDifficulty.Master);

                // Hedef yükseklik kademeli artar
                int targetHeight = baseHeight + (i * 15);

                string levelID = $"{galaxy.ID}_level_{i:D2}";
                string levelName = i < levelNames.Length ? levelNames[i] : $"Level {i + 1}";

                var level = new OdysseyLevelData(levelID, levelName, i, levelType, difficulty, targetHeight);
                level.Description = GenerateLevelDescription(levelType, difficulty);

                // Modifiyeler ekle (ileri seviyelerde)
                if (i >= 6 && baseDifficulty >= OdysseyDifficulty.Normal)
                {
                    level.Modifiers |= OdysseyLevelModifiers.FastVoid;
                }
                if (i >= 8 && baseDifficulty >= OdysseyDifficulty.Hard)
                {
                    level.Modifiers |= OdysseyLevelModifiers.NoCheckpoints;
                }

                // Boss level ayarları
                if (levelType == OdysseyLevelType.Boss)
                {
                    level.HasIntroDialogue = true;
                    level.HasOutroDialogue = true;
                    level.Rewards.FirstCompletionBonus = 500;
                    level.Rewards.FirstPerfectBonus = 1500;
                }

                // İlk level açık
                if (i == 0)
                {
                    level.Status = OdysseyLevelStatus.Unlocked;
                }

                galaxy.Levels.Add(level);
            }
        }

        private string GenerateLevelDescription(OdysseyLevelType type, OdysseyDifficulty difficulty)
        {
            string typeDesc = type switch
            {
                OdysseyLevelType.Normal => "Reach the target height to complete this level.",
                OdysseyLevelType.SpeedRun => "Race against time! Complete the level before time runs out.",
                OdysseyLevelType.Survival => "Stay alive for the required duration.",
                OdysseyLevelType.ComboChallenge => "Build massive combos to achieve your goal.",
                OdysseyLevelType.Collection => "Collect the required items while climbing.",
                OdysseyLevelType.NoHit => "Perfect run required - no mistakes allowed!",
                OdysseyLevelType.Boss => "Face the ultimate challenge of this galaxy.",
                _ => "Complete the objectives to earn stars."
            };

            string diffDesc = difficulty switch
            {
                OdysseyDifficulty.Easy => " A gentle introduction.",
                OdysseyDifficulty.Normal => " Standard difficulty.",
                OdysseyDifficulty.Hard => " This won't be easy.",
                OdysseyDifficulty.Expert => " Only for skilled pilots.",
                OdysseyDifficulty.Master => " The ultimate test.",
                _ => ""
            };

            return typeDesc + diffDesc;
        }
#endif
    }

    #region === STAR MILESTONE ===

    [Serializable]
    public class StarMilestone
    {
        public int RequiredStars;
        public int StarDustReward;
        public int NexusTokenReward;
        public string MilestoneName;
        public string SpecialRewardID;
        public bool IsClaimed;

        public StarMilestone() { }

        public StarMilestone(int stars, int starDust, string name, string specialReward = "")
        {
            RequiredStars = stars;
            StarDustReward = starDust;
            NexusTokenReward = stars / 2;
            MilestoneName = name;
            SpecialRewardID = specialReward;
            IsClaimed = false;
        }
    }

    #endregion
}