// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Nexus/NexusChallengeDatabase.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Görev şablonlarını tutan ScriptableObject
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections.Generic;

namespace SparkShot.Systems.Nexus
{
    [CreateAssetMenu(fileName = "NexusChallengeDatabase", menuName = "SparkShot/Nexus/Challenge Database")]
    public class NexusChallengeDatabase : ScriptableObject
    {
        [Header("=== GÜNLÜK GÖREV ŞABLONLARI ===")]
        [SerializeField] private List<NexusChallengeData> _dailyTemplates = new List<NexusChallengeData>();

        [Header("=== HAFTALIK GÖREV ŞABLONLARI ===")]
        [SerializeField] private List<NexusChallengeData> _weeklyTemplates = new List<NexusChallengeData>();

        [Header("=== ACHIEVEMENT ŞABLONLARI ===")]
        [SerializeField] private List<NexusAchievementData> _achievements = new List<NexusAchievementData>();

        [Header("=== AYARLAR ===")]
        [SerializeField] private int _dailyChallengeCount = 3;
        [SerializeField] private int _weeklyChallengeCount = 5;

        // === PROPERTIES ===
        public List<NexusChallengeData> DailyTemplates => _dailyTemplates;
        public List<NexusChallengeData> WeeklyTemplates => _weeklyTemplates;
        public List<NexusAchievementData> Achievements => _achievements;
        public int DailyChallengeCount => _dailyChallengeCount;
        public int WeeklyChallengeCount => _weeklyChallengeCount;

        /// <summary>
        /// Rastgele günlük görevler seç
        /// </summary>
        public List<NexusChallengeData> GenerateDailyChallenges()
        {
            List<NexusChallengeData> result = new List<NexusChallengeData>();
            List<NexusChallengeData> pool = new List<NexusChallengeData>(_dailyTemplates);

            int count = Mathf.Min(_dailyChallengeCount, pool.Count);

            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, pool.Count);
                NexusChallengeData template = pool[index];
                result.Add(template.Clone());
                pool.RemoveAt(index);
            }

            return result;
        }

        /// <summary>
        /// Rastgele haftalık görevler seç
        /// </summary>
        public List<NexusChallengeData> GenerateWeeklyChallenges()
        {
            List<NexusChallengeData> result = new List<NexusChallengeData>();
            List<NexusChallengeData> pool = new List<NexusChallengeData>(_weeklyTemplates);

            int count = Mathf.Min(_weeklyChallengeCount, pool.Count);

            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, pool.Count);
                NexusChallengeData template = pool[index];
                result.Add(template.Clone());
                pool.RemoveAt(index);
            }

            return result;
        }

        /// <summary>
        /// Achievement'ı ID ile bul
        /// </summary>
        public NexusAchievementData GetAchievement(string id)
        {
            return _achievements.Find(a => a.ID == id);
        }

#if UNITY_EDITOR
        [ContextMenu("🔧 Generate Default Templates")]
        private void GenerateDefaultTemplates()
        {
            _dailyTemplates.Clear();
            _weeklyTemplates.Clear();
            _achievements.Clear();

            // === GÜNLÜK GÖREVLER ===
            _dailyTemplates.Add(new NexusChallengeData(
                "daily_height_50", "Sky Rookie", "Reach height 50",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.ReachHeight, 50, 25));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_height_100", "Cloud Walker", "Reach height 100",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.ReachHeight, 100, 50));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_stardust_200", "Dust Gatherer", "Collect 200 StarDust",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.CollectStarDust, 200, 30));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_stardust_500", "Cosmic Collector", "Collect 500 StarDust",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.CollectStarDust, 500, 75));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_combo_5", "Combo Starter", "Achieve 5x combo",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.AchieveCombo, 5, 40));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_combo_10", "Chain Master", "Achieve 10x combo",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.AchieveCombo, 10, 80));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_launches_20", "Trigger Happy", "Perform 20 launches",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.CompleteLaunches, 20, 35));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_perfect_5", "Precision Pilot", "Perform 5 perfect launches",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.PerfectLaunches, 5, 60));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_play_3", "Daily Player", "Play 3 games",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.PlayGames, 3, 20));

            _dailyTemplates.Add(new NexusChallengeData(
                "daily_ricochet_10", "Bouncer", "Perform 10 ricochets",
                NexusChallengeCategory.Daily, NexusChallengeTrackType.RicochetCount, 10, 45));

            // === HAFTALIK GÖREVLER ===
            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_height_500", "Stratosphere", "Reach height 500",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.ReachHeight, 500, 200));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_stardust_5000", "Star Hoarder", "Collect 5000 StarDust",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.CollectStarDust, 5000, 300));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_combo_25", "Combo Legend", "Achieve 25x combo",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.AchieveCombo, 25, 350));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_play_20", "Dedicated", "Play 20 games",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.PlayGames, 20, 150));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_perfect_25", "Perfectionist", "Perform 25 perfect launches",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.PerfectLaunches, 25, 250));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_survive_300", "Survivor", "Survive for 300 seconds total",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.SurviveTime, 300, 275));

            _weeklyTemplates.Add(new NexusChallengeData(
                "weekly_planets_100", "Explorer", "Visit 100 planets",
                NexusChallengeCategory.Weekly, NexusChallengeTrackType.VisitPlanets, 100, 225));

            // === ACHIEVEMENTS ===
            _achievements.Add(new NexusAchievementData
            {
                ID = "ach_first_flight",
                DisplayName = "First Flight",
                Description = "Complete your first game",
                RewardTokens = 50,
                IsHidden = false
            });

            _achievements.Add(new NexusAchievementData
            {
                ID = "ach_sky_high",
                DisplayName = "Sky High",
                Description = "Reach height 1000",
                RewardTokens = 200,
                IsHidden = false
            });

            _achievements.Add(new NexusAchievementData
            {
                ID = "ach_combo_master",
                DisplayName = "Combo Master",
                Description = "Achieve 50x combo",
                RewardTokens = 500,
                IsHidden = false
            });

            _achievements.Add(new NexusAchievementData
            {
                ID = "ach_millionaire",
                DisplayName = "Stardust Millionaire",
                Description = "Collect 1,000,000 total StarDust",
                RewardTokens = 1000,
                IsHidden = true,
                HiddenDescription = "???"
            });

            Debug.Log($"[NexusChallengeDatabase] Generated {_dailyTemplates.Count} daily, {_weeklyTemplates.Count} weekly, {_achievements.Count} achievements");
            
            #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
            #endif
        }
#endif
    }
}