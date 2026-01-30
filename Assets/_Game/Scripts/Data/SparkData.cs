using UnityEngine;

namespace SparkShot.Data
{
    [CreateAssetMenu(fileName = "Spark_New", menuName = "SparkShot/Spark Data")]
    public class SparkData : ScriptableObject
    {
        [Header("=== TEMEL BİLGİLER ===")]
        public string SparkID;
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite Icon;
        public Sprite SparkSprite;
        public RuntimeAnimatorController Animator;

        [Header("=== STATS ===")]
        [Range(0.5f, 2f)] public float SpeedMultiplier = 1f;
        [Range(0.5f, 2f)] public float LaunchPowerMultiplier = 1f;
        [Range(0.5f, 2f)] public float OrbitSpeedMultiplier = 1f;
        [Range(0f, 1f)] public float AirDashCooldownReduction = 0f;

        [Header("=== ÖZEL YETENEKLER ===")]
        public SparkAbility PrimaryAbility;
        public SparkAbility SecondaryAbility;

        [Header("=== GÖRSEL ===")]
        public Color PrimaryColor = Color.cyan;
        public Color SecondaryColor = Color.magenta;
        public Color TrailColor = Color.white;
        public Gradient TrailGradient;

        [Header("=== UNLOCK ===")]
        public bool IsUnlockedByDefault = false;
        public int UnlockCost = 1000;
        public string UnlockRequirement;

        [Header("=== SES ===")]
        public AudioClip LaunchSound;
        public AudioClip OrbitSound;
        public AudioClip AbilitySound;
    }

    [System.Serializable]
    public class SparkAbility
    {
        public string AbilityName;
        public string Description;
        public Sprite Icon;
        public float Cooldown = 5f;
        public AbilityType Type;
    }

    public enum AbilityType
    {
        None,
        DoubleJump,
        Shield,
        Dash,
        SlowMotion,
        Magnet,
        GhostMode,
        ExplosiveImpact,
        Teleport
    }
}