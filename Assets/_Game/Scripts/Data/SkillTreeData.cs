using UnityEngine;
using System.Collections.Generic;

namespace SparkShot.Data
{
    [CreateAssetMenu(fileName = "SkillTree", menuName = "SparkShot/Skill Tree")]
    public class SkillTreeData : ScriptableObject
    {
        public List<SkillNode> Skills = new List<SkillNode>();
    }

    [System.Serializable]
    public class SkillNode
    {
        public string SkillID;
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite Icon;
        
        [Header("Stats")]
        public SkillType Type;
        public float Value;
        public int MaxLevel = 5;
        
        [Header("Unlock")]
        public int BaseCost = 100;
        public int CostPerLevel = 50;
        public List<string> Prerequisites;
        
        [Header("Position")]
        public Vector2 TreePosition;
    }

    public enum SkillType
    {
        LaunchPower,
        OrbitSpeed,
        MaxVelocity,
        AirDashPower,
        ComboMultiplier,
        StarDustBonus,
        ShieldDuration,
        SlowMotionDuration,
        StartingHeight,
        LuckBonus
    }
}