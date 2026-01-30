using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;
using SparkShot.Data;

namespace SparkShot.Systems
{
    public class SparkManager : Singleton<SparkManager>
    {
        [Header("=== SPARK KOLEKSİYONU ===")]
        [SerializeField] private List<SparkData> _allSparks = new List<SparkData>();
        [SerializeField] private SparkData _defaultSpark;

        [Header("=== MEVCUT SPARK ===")]
        [SerializeField] private SparkData _currentSpark;

        private HashSet<string> _unlockedSparks = new HashSet<string>();
        private const string SAVE_KEY = "UnlockedSparks";
        private const string SELECTED_KEY = "SelectedSpark";

        public SparkData CurrentSpark => _currentSpark;
        public List<SparkData> AllSparks => _allSparks;

        protected override void OnSingletonAwake()
        {
            LoadUnlockedSparks();
            LoadSelectedSpark();
            Debug.Log("[SparkManager] Initialized - Current: " + (_currentSpark != null ? _currentSpark.DisplayName : "None"));
        }

        public bool IsSparkUnlocked(SparkData spark)
        {
            if (spark == null) return false;
            if (spark.IsUnlockedByDefault) return true;
            return _unlockedSparks.Contains(spark.SparkID);
        }

        public bool UnlockSpark(SparkData spark)
        {
            if (spark == null) return false;
            if (IsSparkUnlocked(spark)) return true;

            int currentStarDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            if (currentStarDust < spark.UnlockCost) return false;

            PlayerPrefs.SetInt("TotalStarDust", currentStarDust - spark.UnlockCost);
            _unlockedSparks.Add(spark.SparkID);
            SaveUnlockedSparks();

            Debug.Log("[SparkManager] Unlocked: " + spark.DisplayName);
            return true;
        }

        public bool SelectSpark(SparkData spark)
        {
            if (spark == null) return false;
            if (!IsSparkUnlocked(spark)) return false;

            _currentSpark = spark;
            PlayerPrefs.SetString(SELECTED_KEY, spark.SparkID);
            PlayerPrefs.Save();

            ApplySparkToPlayer();
            Debug.Log("[SparkManager] Selected: " + spark.DisplayName);
            return true;
        }

        public void ApplySparkToPlayer()
        {
            if (_currentSpark == null) return;

            var spark = FindFirstObjectByType<SparkShot.Gameplay.SparkController>();
            if (spark == null) return;

            var spriteRenderer = spark.GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null && _currentSpark.SparkSprite != null)
            {
                spriteRenderer.sprite = _currentSpark.SparkSprite;
                spriteRenderer.color = _currentSpark.PrimaryColor;
            }

            var trail = spark.GetComponentInChildren<TrailRenderer>();
            if (trail != null && _currentSpark.TrailGradient != null)
            {
                trail.colorGradient = _currentSpark.TrailGradient;
            }
        }

        public SparkData GetSparkByID(string id)
        {
            foreach (var spark in _allSparks)
            {
                if (spark.SparkID == id) return spark;
            }
            return null;
        }

        private void SaveUnlockedSparks()
        {
            string data = string.Join(",", _unlockedSparks);
            PlayerPrefs.SetString(SAVE_KEY, data);
            PlayerPrefs.Save();
        }

        private void LoadUnlockedSparks()
        {
            _unlockedSparks.Clear();
            string data = PlayerPrefs.GetString(SAVE_KEY, "");
            
            if (!string.IsNullOrEmpty(data))
            {
                string[] ids = data.Split(',');
                foreach (string id in ids)
                {
                    if (!string.IsNullOrEmpty(id))
                        _unlockedSparks.Add(id);
                }
            }

            foreach (var spark in _allSparks)
            {
                if (spark.IsUnlockedByDefault)
                    _unlockedSparks.Add(spark.SparkID);
            }
        }

        private void LoadSelectedSpark()
        {
            string selectedID = PlayerPrefs.GetString(SELECTED_KEY, "");

            if (!string.IsNullOrEmpty(selectedID))
            {
                _currentSpark = GetSparkByID(selectedID);
            }

            if (_currentSpark != null)
            {
                return;
            }
            _currentSpark = _defaultSpark;
        }
    }
}