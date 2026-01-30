using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class AchievementManager : Singleton<AchievementManager>
    {
        [Header("=== BAŞARIMLAR ===")]
        [SerializeField] private List<Achievement> _allAchievements = new List<Achievement>();

        private HashSet<string> _unlockedAchievements = new HashSet<string>();
        private Dictionary<string, int> _progress = new Dictionary<string, int>();
        private const string SAVE_KEY = "Achievements";
        private const string PROGRESS_KEY = "AchievementProgress";

        public List<Achievement> AllAchievements => _allAchievements;
        public int UnlockedCount => _unlockedAchievements.Count;
        public int TotalCount => _allAchievements.Count;

        protected override void OnSingletonAwake()
        {
            CreateDefaultAchievements();
            LoadAchievements();
            SubscribeToEvents();
            Debug.Log("[AchievementManager] Initialized - " + UnlockedCount + "/" + TotalCount + " unlocked");
        }

        private void CreateDefaultAchievements()
        {
            if (_allAchievements.Count > 0) return;

            _allAchievements.Add(new Achievement { ID = "first_launch", Name = "First Steps", Description = "Launch for the first time", Reward = 50, Type = AchievementType.Single });
            _allAchievements.Add(new Achievement { ID = "combo_5", Name = "Combo Starter", Description = "Reach 5x combo", TargetValue = 5, Reward = 100, Type = AchievementType.Combo });
            _allAchievements.Add(new Achievement { ID = "combo_10", Name = "Combo Pro", Description = "Reach 10x combo", TargetValue = 10, Reward = 200, Type = AchievementType.Combo });
            _allAchievements.Add(new Achievement { ID = "combo_25", Name = "Combo Master", Description = "Reach 25x combo", TargetValue = 25, Reward = 500, Type = AchievementType.Combo });
            _allAchievements.Add(new Achievement { ID = "combo_50", Name = "Combo Legend", Description = "Reach 50x combo", TargetValue = 50, Reward = 1000, Type = AchievementType.Combo });
            
            _allAchievements.Add(new Achievement { ID = "height_25", Name = "Rising Star", Description = "Reach height 25", TargetValue = 25, Reward = 100, Type = AchievementType.Height });
            _allAchievements.Add(new Achievement { ID = "height_50", Name = "Cloud Walker", Description = "Reach height 50", TargetValue = 50, Reward = 200, Type = AchievementType.Height });
            _allAchievements.Add(new Achievement { ID = "height_100", Name = "Sky Dweller", Description = "Reach height 100", TargetValue = 100, Reward = 500, Type = AchievementType.Height });
            _allAchievements.Add(new Achievement { ID = "height_200", Name = "Space Explorer", Description = "Reach height 200", TargetValue = 200, Reward = 1000, Type = AchievementType.Height });
            
            _allAchievements.Add(new Achievement { ID = "score_1000", Name = "Point Collector", Description = "Score 1,000 points", TargetValue = 1000, Reward = 50, Type = AchievementType.Score });
            _allAchievements.Add(new Achievement { ID = "score_10000", Name = "High Scorer", Description = "Score 10,000 points", TargetValue = 10000, Reward = 200, Type = AchievementType.Score });
            _allAchievements.Add(new Achievement { ID = "score_50000", Name = "Score King", Description = "Score 50,000 points", TargetValue = 50000, Reward = 500, Type = AchievementType.Score });
            
            _allAchievements.Add(new Achievement { ID = "stardust_1000", Name = "Dust Gatherer", Description = "Collect 1,000 total StarDust", TargetValue = 1000, Reward = 100, Type = AchievementType.TotalStarDust });
            _allAchievements.Add(new Achievement { ID = "stardust_10000", Name = "Star Collector", Description = "Collect 10,000 total StarDust", TargetValue = 10000, Reward = 500, Type = AchievementType.TotalStarDust });
            
            _allAchievements.Add(new Achievement { ID = "runs_10", Name = "Persistent", Description = "Complete 10 runs", TargetValue = 10, Reward = 100, Type = AchievementType.TotalRuns });
            _allAchievements.Add(new Achievement { ID = "runs_50", Name = "Dedicated", Description = "Complete 50 runs", TargetValue = 50, Reward = 300, Type = AchievementType.TotalRuns });
            _allAchievements.Add(new Achievement { ID = "runs_100", Name = "Veteran", Description = "Complete 100 runs", TargetValue = 100, Reward = 500, Type = AchievementType.TotalRuns });
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Subscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboChanged);
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboChanged);
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            base.OnDestroy();
        }

        private void OnLaunched(SparkLaunchedEvent e)
        {
            UnlockAchievement("first_launch");
        }

        private void OnRunEnded(PlayerDiedEvent e)
        {
            IncrementProgress(AchievementType.TotalRuns, 1);
            
            if (GameManager.HasInstance)
            {
                CheckAchievements(AchievementType.Score, GameManager.Instance.CurrentScore);
            }
        }

        private void OnComboChanged(ComboMilestoneEvent e)
        {
            CheckAchievements(AchievementType.Combo, e.ComboCount);
        }

        private void OnHeightChanged(HeightChangedEvent e)
        {
            CheckAchievements(AchievementType.Height, (int)e.CurrentHeight);
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            if (e.Type == LootType.StarDust)
            {
                IncrementProgress(AchievementType.TotalStarDust, e.Amount);
            }
        }

        private void CheckAchievements(AchievementType type, int value)
        {
            foreach (var achievement in _allAchievements)
            {
                if (achievement.Type == type && !IsUnlocked(achievement.ID))
                {
                    if (value >= achievement.TargetValue)
                    {
                        UnlockAchievement(achievement.ID);
                    }
                }
            }
        }

        private void IncrementProgress(AchievementType type, int amount)
        {
            foreach (var achievement in _allAchievements)
            {
                if (achievement.Type == type && !IsUnlocked(achievement.ID))
                {
                    int current = GetProgress(achievement.ID);
                    current += amount;
                    SetProgress(achievement.ID, current);

                    if (current >= achievement.TargetValue)
                    {
                        UnlockAchievement(achievement.ID);
                    }
                }
            }
        }

        public bool IsUnlocked(string id)
        {
            return _unlockedAchievements.Contains(id);
        }

        public int GetProgress(string id)
        {
            return _progress.TryGetValue(id, out int val) ? val : 0;
        }

        private void SetProgress(string id, int value)
        {
            _progress[id] = value;
            SaveAchievements();
        }

        private void UnlockAchievement(string id)
        {
            if (_unlockedAchievements.Contains(id)) return;

            Achievement achievement = GetAchievement(id);
            if (achievement == null) return;

            _unlockedAchievements.Add(id);
            
            int starDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            PlayerPrefs.SetInt("TotalStarDust", starDust + achievement.Reward);

            SaveAchievements();
            Debug.Log("[Achievement] Unlocked: " + achievement.Name + " - Reward: " + achievement.Reward);

            if (UI.HypernovaUIManager.Instance != null)
            {
                UI.HypernovaUIManager.Instance.ShowCenterMessage("Achievement: " + achievement.Name, 2f);
            }
        }

        public Achievement GetAchievement(string id)
        {
            foreach (var a in _allAchievements)
            {
                if (a.ID == id) return a;
            }
            return null;
        }

        private void SaveAchievements()
        {
            PlayerPrefs.SetString(SAVE_KEY, string.Join(",", _unlockedAchievements));

            List<string> progressList = new List<string>();
            foreach (var kvp in _progress)
            {
                progressList.Add(kvp.Key + ":" + kvp.Value);
            }
            PlayerPrefs.SetString(PROGRESS_KEY, string.Join(",", progressList));
            PlayerPrefs.Save();
        }

        private void LoadAchievements()
        {
            _unlockedAchievements.Clear();
            string data = PlayerPrefs.GetString(SAVE_KEY, "");
            if (!string.IsNullOrEmpty(data))
            {
                string[] ids = data.Split(',');
                foreach (string id in ids)
                {
                    if (!string.IsNullOrEmpty(id))
                        _unlockedAchievements.Add(id);
                }
            }

            _progress.Clear();
            string progressData = PlayerPrefs.GetString(PROGRESS_KEY, "");
            if (!string.IsNullOrEmpty(progressData))
            {
                string[] entries = progressData.Split(',');
                foreach (string entry in entries)
                {
                    string[] parts = entry.Split(':');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int val))
                    {
                        _progress[parts[0]] = val;
                    }
                }
            }
        }
    }

    [System.Serializable]
    public class Achievement
    {
        public string ID;
        public string Name;
        public string Description;
        public Sprite Icon;
        public int TargetValue;
        public int Reward;
        public AchievementType Type;
    }

    public enum AchievementType
    {
        Single,
        Combo,
        Height,
        Score,
        TotalStarDust,
        TotalRuns
    }
}