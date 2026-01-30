using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class StatsManager : Singleton<StatsManager>
    {
        private PlayerStats _stats;
        private const string SAVE_KEY = "PlayerStats";

        public PlayerStats Stats => _stats;

        protected override void OnSingletonAwake()
        {
            LoadStats();
            SubscribeToEvents();
            Debug.Log("[StatsManager] Initialized - Total Runs: " + _stats.TotalRuns);
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboChanged);
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnRunEnded);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnLaunched);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboChanged);
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            base.OnDestroy();
        }

        private void OnRunEnded(PlayerDiedEvent e)
        {
            _stats.TotalRuns++;
            _stats.TotalPlayTime += Time.time;

            if (GameManager.HasInstance)
            {
                int score = GameManager.Instance.CurrentScore;
                _stats.TotalScore += score;
                if (score > _stats.BestScore) _stats.BestScore = score;
            }

            SaveStats();
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            if (e.Type == LootType.StarDust)
            {
                _stats.TotalStarDustCollected += e.Amount;
            }
            _stats.TotalLootCollected++;
        }

        private void OnLaunched(SparkLaunchedEvent e)
        {
            _stats.TotalLaunches++;
        }

        private void OnComboChanged(ComboMilestoneEvent e)
        {
            if (e.ComboCount > _stats.BestCombo)
            {
                _stats.BestCombo = e.ComboCount;
            }
        }

        private void OnHeightChanged(HeightChangedEvent e)
        {
            if (e.CurrentHeight > _stats.BestHeight)
            {
                _stats.BestHeight = e.CurrentHeight;
            }
        }

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            _stats.TotalRicochets++;
        }

        private void SaveStats()
        {
            string json = JsonUtility.ToJson(_stats);
            PlayerPrefs.SetString(SAVE_KEY, json);
            PlayerPrefs.Save();
        }

        private void LoadStats()
        {
            string json = PlayerPrefs.GetString(SAVE_KEY, "");
            if (!string.IsNullOrEmpty(json))
            {
                _stats = JsonUtility.FromJson<PlayerStats>(json);
            }
            else
            {
                _stats = new PlayerStats();
            }
        }

        public void ResetStats()
        {
            _stats = new PlayerStats();
            SaveStats();
            Debug.Log("[StatsManager] Stats reset");
        }
    }

    [System.Serializable]
    public class PlayerStats
    {
        public int TotalRuns;
        public int TotalScore;
        public int BestScore;
        public int BestCombo;
        public float BestHeight;
        public int TotalLaunches;
        public int TotalRicochets;
        public int TotalLootCollected;
        public int TotalStarDustCollected;
        public float TotalPlayTime;

        public string FormattedPlayTime
        {
            get
            {
                int hours = (int)(TotalPlayTime / 3600);
                int minutes = (int)((TotalPlayTime % 3600) / 60);
                return hours + "h " + minutes + "m";
            }
        }
    }
}