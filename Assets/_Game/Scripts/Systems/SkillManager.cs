using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;
using SparkShot.Data;

namespace SparkShot.Systems
{
    public class SkillManager : Singleton<SkillManager>
    {
        [Header("=== VERİ ===")]
        [SerializeField] private SkillTreeData _skillTreeData;

        private Dictionary<string, int> _skillLevels = new Dictionary<string, int>();
        private const string SAVE_KEY = "SkillLevels";

        public SkillTreeData SkillTree => _skillTreeData;

        protected override void OnSingletonAwake()
        {
            LoadSkillLevels();
            Debug.Log("[SkillManager] Initialized - " + _skillLevels.Count + " skills loaded");
        }

        public int GetSkillLevel(string skillID)
        {
            return _skillLevels.TryGetValue(skillID, out int level) ? level : 0;
        }

        public float GetSkillValue(SkillType type)
        {
            float totalValue = 0f;

            if (_skillTreeData == null) return totalValue;

            foreach (var skill in _skillTreeData.Skills)
            {
                if (skill.Type == type)
                {
                    int level = GetSkillLevel(skill.SkillID);
                    totalValue += skill.Value * level;
                }
            }

            return totalValue;
        }

        public bool CanUpgradeSkill(string skillID)
        {
            var skill = GetSkillNode(skillID);
            if (skill == null) return false;

            int currentLevel = GetSkillLevel(skillID);
            if (currentLevel >= skill.MaxLevel) return false;

            int cost = skill.BaseCost + (skill.CostPerLevel * currentLevel);
            int starDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            if (starDust < cost) return false;

            foreach (string prereq in skill.Prerequisites)
            {
                if (GetSkillLevel(prereq) <= 0) return false;
            }

            return true;
        }

        public bool UpgradeSkill(string skillID)
        {
            if (!CanUpgradeSkill(skillID)) return false;

            var skill = GetSkillNode(skillID);
            int currentLevel = GetSkillLevel(skillID);
            int cost = skill.BaseCost + (skill.CostPerLevel * currentLevel);

            int starDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            PlayerPrefs.SetInt("TotalStarDust", starDust - cost);

            _skillLevels[skillID] = currentLevel + 1;
            SaveSkillLevels();

            Debug.Log("[SkillManager] Upgraded " + skillID + " to level " + (currentLevel + 1));
            return true;
        }

        public int GetUpgradeCost(string skillID)
        {
            var skill = GetSkillNode(skillID);
            if (skill == null) return 0;

            int currentLevel = GetSkillLevel(skillID);
            return skill.BaseCost + (skill.CostPerLevel * currentLevel);
        }

        private SkillNode GetSkillNode(string skillID)
        {
            if (_skillTreeData == null) return null;

            foreach (var skill in _skillTreeData.Skills)
            {
                if (skill.SkillID == skillID) return skill;
            }
            return null;
        }

        private void SaveSkillLevels()
        {
            List<string> entries = new List<string>();
            foreach (var kvp in _skillLevels)
            {
                entries.Add(kvp.Key + ":" + kvp.Value);
            }
            PlayerPrefs.SetString(SAVE_KEY, string.Join(",", entries));
            PlayerPrefs.Save();
        }

        private void LoadSkillLevels()
        {
            _skillLevels.Clear();
            string data = PlayerPrefs.GetString(SAVE_KEY, "");

            if (string.IsNullOrEmpty(data)) return;

            string[] entries = data.Split(',');
            foreach (string entry in entries)
            {
                string[] parts = entry.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int level))
                {
                    _skillLevels[parts[0]] = level;
                }
            }
        }

        public void ResetAllSkills()
        {
            int refund = 0;
            foreach (var kvp in _skillLevels)
            {
                var skill = GetSkillNode(kvp.Key);
                if (skill != null)
                {
                    for (int i = 0; i < kvp.Value; i++)
                    {
                        refund += skill.BaseCost + (skill.CostPerLevel * i);
                    }
                }
            }

            int currentStarDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            PlayerPrefs.SetInt("TotalStarDust", currentStarDust + refund);

            _skillLevels.Clear();
            SaveSkillLevels();

            Debug.Log("[SkillManager] Reset all skills. Refunded: " + refund);
        }
    }
}