using UnityEngine;
using System;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class ChallengeManager : Singleton<ChallengeManager>
    {
        [Header("=== GÜNLÜK GÖREVLER ===")]
        [SerializeField] private List<ChallengeData> _dailyChallengePool = new List<ChallengeData>();
        
        [Header("=== HAFTALIK GÖREVLER ===")]
        [SerializeField] private List<ChallengeData> _weeklyChallengePool = new List<ChallengeData>();

        private List<ActiveChallenge> _activeDailies = new List<ActiveChallenge>();
        private List<ActiveChallenge> _activeWeeklies = new List<ActiveChallenge>();

        private const string DAILY_KEY = "DailyChallenges";
        private const string WEEKLY_KEY = "WeeklyChallenges";
        private const string LAST_DAILY_KEY = "LastDailyReset";
        private const string LAST_WEEKLY_KEY = "LastWeeklyReset";

        public List<ActiveChallenge> DailyChallenges => _activeDailies;
        public List<ActiveChallenge> WeeklyChallenges => _activeWeeklies;

        protected override void OnSingletonAwake()
        {
            CreateDefaultChallenges();
            CheckAndResetChallenges();
            SubscribeToEvents();
            Debug.Log("[ChallengeManager] Initialized");
        }

        private void CreateDefaultChallenges()
        {
            if (_dailyChallengePool.Count == 0)
            {
                _dailyChallengePool.Add(new ChallengeData { ID = "daily_score_5000", Name = "Score Hunter", Description = "Score 5,000 points in a single run", Type = ChallengeType.ScoreInRun, TargetValue = 5000, Reward = 100 });
                _dailyChallengePool.Add(new ChallengeData { ID = "daily_combo_10", Name = "Combo Master", Description = "Reach a 10x combo", Type = ChallengeType.MaxCombo, TargetValue = 10, Reward = 150 });
                _dailyChallengePool.Add(new ChallengeData { ID = "daily_height_50", Name = "Sky High", Description = "Reach height 50", Type = ChallengeType.MaxHeight, TargetValue = 50, Reward = 120 });
                _dailyChallengePool.Add(new ChallengeData { ID = "daily_stardust_200", Name = "Dust Collector", Description = "Collect 200 StarDust", Type = ChallengeType.CollectStarDust, TargetValue = 200, Reward = 80 });
                _dailyChallengePool.Add(new ChallengeData { ID = "daily_runs_3", Name = "Persistent", Description = "Complete 3 runs", Type = ChallengeType.CompleteRuns, TargetValue = 3, Reward = 100 });
            }

            if (_weeklyChallengePool.Count == 0)
            {
                _weeklyChallengePool.Add(new ChallengeData { ID = "weekly_score_50000", Name = "Score Legend", Description = "Accumulate 50,000 total score", Type = ChallengeType.TotalScore, TargetValue = 50000, Reward = 500 });
                _weeklyChallengePool.Add(new ChallengeData { ID = "weekly_combo_25", Name = "Combo God", Description = "Reach a 25x combo", Type = ChallengeType.MaxCombo, TargetValue = 25, Reward = 750 });
                _weeklyChallengePool.Add(new ChallengeData { ID = "weekly_runs_20", Name = "Dedicated", Description = "Complete 20 runs", Type = ChallengeType.CompleteRuns, TargetValue = 20, Reward = 600 });
            }
        }

        private void CheckAndResetChallenges()
        {
            DateTime now = DateTime.UtcNow;
            
            string lastDailyStr = PlayerPrefs.GetString(LAST_DAILY_KEY, "");
            if (string.IsNullOrEmpty(lastDailyStr) || DateTime.Parse(lastDailyStr).Date != now.Date)
            {
                GenerateNewDailies();
                PlayerPrefs.SetString(LAST_DAILY_KEY, now.ToString("o"));
            }
            else
            {
                LoadChallenges(DAILY_KEY, _activeDailies);
            }

            string lastWeeklyStr = PlayerPrefs.GetString(LAST_WEEKLY_KEY, "");
            DateTime lastWeekly = string.IsNullOrEmpty(lastWeeklyStr) ? DateTime.MinValue : DateTime.Parse(lastWeeklyStr);
            int weekDiff = (now - lastWeekly).Days;
            
            if (weekDiff >= 7 || string.IsNullOrEmpty(lastWeeklyStr))
            {
                GenerateNewWeeklies();
                PlayerPrefs.SetString(LAST_WEEKLY_KEY, now.ToString("o"));
            }
            else
            {
                LoadChallenges(WEEKLY_KEY, _activeWeeklies);
            }

            PlayerPrefs.Save();
        }

        private void GenerateNewDailies()
        {
            _activeDailies.Clear();
            List<ChallengeData> pool = new List<ChallengeData>(_dailyChallengePool);
            
            for (int i = 0; i < Mathf.Min(3, pool.Count); i++)
            {
                int index = UnityEngine.Random.Range(0, pool.Count);
                _activeDailies.Add(new ActiveChallenge(pool[index]));
                pool.RemoveAt(index);
            }

            SaveChallenges(DAILY_KEY, _activeDailies);
            Debug.Log("[ChallengeManager] Generated " + _activeDailies.Count + " daily challenges");
        }

        private void GenerateNewWeeklies()
        {
            _activeWeeklies.Clear();
            List<ChallengeData> pool = new List<ChallengeData>(_weeklyChallengePool);

            for (int i = 0; i < Mathf.Min(2, pool.Count); i++)
            {
                int index = UnityEngine.Random.Range(0, pool.Count);
                _activeWeeklies.Add(new ActiveChallenge(pool[index]));
                pool.RemoveAt(index);
            }

            SaveChallenges(WEEKLY_KEY, _activeWeeklies);
            Debug.Log("[ChallengeManager] Generated " + _activeWeeklies.Count + " weekly challenges");
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboChanged);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboChanged);
            base.OnDestroy();
        }

        private void OnRunEnded(PlayerDiedEvent e)
        {
            UpdateChallenges(ChallengeType.CompleteRuns, 1);
            
            if (GameManager.HasInstance)
            {
                UpdateChallenges(ChallengeType.ScoreInRun, GameManager.Instance.CurrentScore);
                UpdateChallenges(ChallengeType.TotalScore, GameManager.Instance.CurrentScore);
            }
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            if (e.Type == LootType.StarDust)
            {
                UpdateChallenges(ChallengeType.CollectStarDust, e.Amount);
            }
        }

        private void OnHeightChanged(HeightChangedEvent e)
        {
            UpdateChallenges(ChallengeType.MaxHeight, (int)e.CurrentHeight);
        }

        private void OnComboChanged(ComboMilestoneEvent e)
        {
            UpdateChallenges(ChallengeType.MaxCombo, e.ComboCount);
        }

        private void UpdateChallenges(ChallengeType type, int value)
        {
            bool changed = false;

            foreach (var challenge in _activeDailies)
            {
                if (challenge.Data.Type == type && !challenge.IsCompleted)
                {
                    if (type == ChallengeType.MaxCombo || type == ChallengeType.MaxHeight || type == ChallengeType.ScoreInRun)
                    {
                        if (value > challenge.Progress)
                        {
                            challenge.Progress = value;
                            changed = true;
                        }
                    }
                    else
                    {
                        challenge.Progress += value;
                        changed = true;
                    }

                    if (challenge.Progress >= challenge.Data.TargetValue && !challenge.IsCompleted)
                    {
                        challenge.IsCompleted = true;
                        ClaimReward(challenge);
                    }
                }
            }

            foreach (var challenge in _activeWeeklies)
            {
                if (challenge.Data.Type == type && !challenge.IsCompleted)
                {
                    if (type == ChallengeType.MaxCombo || type == ChallengeType.MaxHeight)
                    {
                        if (value > challenge.Progress)
                        {
                            challenge.Progress = value;
                            changed = true;
                        }
                    }
                    else
                    {
                        challenge.Progress += value;
                        changed = true;
                    }

                    if (challenge.Progress >= challenge.Data.TargetValue && !challenge.IsCompleted)
                    {
                        challenge.IsCompleted = true;
                        ClaimReward(challenge);
                    }
                }
            }

            if (changed)
            {
                SaveChallenges(DAILY_KEY, _activeDailies);
                SaveChallenges(WEEKLY_KEY, _activeWeeklies);
            }
        }

        private void ClaimReward(ActiveChallenge challenge)
        {
            int current = PlayerPrefs.GetInt("TotalStarDust", 0);
            PlayerPrefs.SetInt("TotalStarDust", current + challenge.Data.Reward);
            PlayerPrefs.Save();

            Debug.Log("[ChallengeManager] Completed: " + challenge.Data.Name + " - Reward: " + challenge.Data.Reward);
        }

        private void SaveChallenges(string key, List<ActiveChallenge> challenges)
        {
            List<string> data = new List<string>();
            foreach (var c in challenges)
            {
                data.Add(c.Data.ID + "|" + c.Progress + "|" + (c.IsCompleted ? "1" : "0"));
            }
            PlayerPrefs.SetString(key, string.Join(";", data));
            PlayerPrefs.Save();
        }

        private void LoadChallenges(string key, List<ActiveChallenge> targetList)
        {
            targetList.Clear();
            string data = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(data)) return;

            string[] entries = data.Split(';');
            foreach (string entry in entries)
            {
                string[] parts = entry.Split('|');
                if (parts.Length == 3)
                {
                    ChallengeData cd = FindChallengeData(parts[0]);
                    if (cd != null)
                    {
                        var active = new ActiveChallenge(cd);
                        active.Progress = int.Parse(parts[1]);
                        active.IsCompleted = parts[2] == "1";
                        targetList.Add(active);
                    }
                }
            }
        }

        private ChallengeData FindChallengeData(string id)
        {
            foreach (var c in _dailyChallengePool)
                if (c.ID == id) return c;
            foreach (var c in _weeklyChallengePool)
                if (c.ID == id) return c;
            return null;
        }
    }

    [System.Serializable]
    public class ChallengeData
    {
        public string ID;
        public string Name;
        public string Description;
        public ChallengeType Type;
        public int TargetValue;
        public int Reward;
    }

    [System.Serializable]
    public class ActiveChallenge
    {
        public ChallengeData Data;
        public int Progress;
        public bool IsCompleted;

        public ActiveChallenge(ChallengeData data)
        {
            Data = data;
            Progress = 0;
            IsCompleted = false;
        }

        public float ProgressPercent => Mathf.Clamp01((float)Progress / Data.TargetValue);
    }

    public enum ChallengeType
    {
        ScoreInRun,
        TotalScore,
        MaxCombo,
        MaxHeight,
        CollectStarDust,
        CompleteRuns,
        PerfectLaunches,
        BouncerHits
    }
}