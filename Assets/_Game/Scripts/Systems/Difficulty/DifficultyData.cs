// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Difficulty/DifficultyData.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Zorluk seviyesi veri yapısı (FNF tarzı)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;

namespace SparkShot.Systems.Difficulty
{
    /// <summary>
    /// Zorluk seviyesi enum
    /// </summary>
    public enum DifficultyLevel
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Expert = 3,    // Bonus zorluk
        Nightmare = 4  // Bonus zorluk
    }

    /// <summary>
    /// Tek bir zorluk seviyesinin tüm ayarları
    /// </summary>
    [Serializable]
    public class DifficultySettings
    {
        [Header("=== KİMLİK ===")]
        public string ID;
        public string DisplayName;
        public string Description;
        public Sprite Icon;
        public Color ThemeColor = Color.white;

        [Header("=== VOID AYARLARI ===")]
        [Tooltip("Void'un yükselme hızı çarpanı")]
        [Range(0.3f, 3f)] public float VoidSpeedMultiplier = 1f;
        
        [Tooltip("Void'un başlangıç mesafesi")]
        [Range(5f, 20f)] public float VoidStartDistance = 10f;
        
        [Tooltip("Void hızlanma oranı (zaman geçtikçe)")]
        [Range(0f, 0.5f)] public float VoidAcceleration = 0.1f;

        [Header("=== GEZEGEN AYARLARI ===")]
        [Tooltip("Gezegenler arası mesafe çarpanı")]
        [Range(0.5f, 2f)] public float PlanetGapMultiplier = 1f;
        
        [Tooltip("Gezegen spawn yoğunluğu")]
        [Range(0.5f, 2f)] public float PlanetDensity = 1f;
        
        [Tooltip("Tehlikeli gezegen spawn oranı")]
        [Range(0f, 0.5f)] public float TrapPlanetChance = 0.1f;
        
        [Tooltip("Bouncer gezegen spawn oranı")]
        [Range(0f, 0.4f)] public float BouncerPlanetChance = 0.15f;
        
        [Tooltip("Moving gezegen spawn oranı")]
        [Range(0f, 0.3f)] public float MovingPlanetChance = 0.05f;

        [Header("=== OYUNCU AYARLARI ===")]
        [Tooltip("Spark hareket hızı çarpanı")]
        [Range(0.7f, 1.5f)] public float SparkSpeedMultiplier = 1f;
        
        [Tooltip("Yörünge hızı çarpanı")]
        [Range(0.7f, 1.5f)] public float OrbitSpeedMultiplier = 1f;
        
        [Tooltip("Fırlatma gücü çarpanı")]
        [Range(0.8f, 1.3f)] public float LaunchPowerMultiplier = 1f;

        [Header("=== ÖDÜL AYARLARI ===")]
        [Tooltip("Skor çarpanı")]
        [Range(0.5f, 3f)] public float ScoreMultiplier = 1f;
        
        [Tooltip("StarDust drop çarpanı")]
        [Range(0.5f, 2f)] public float LootMultiplier = 1f;
        
        [Tooltip("Nexus Token bonus çarpanı")]
        [Range(0.5f, 2f)] public float TokenMultiplier = 1f;

        [Header("=== TOLERANS AYARLARI ===")]
        [Tooltip("Perfect launch penceresi (saniye)")]
        [Range(0.05f, 0.3f)] public float PerfectLaunchWindow = 0.15f;
        
        [Tooltip("Catch radius bonus")]
        [Range(-0.5f, 1f)] public float CatchRadiusBonus = 0f;

        [Header("=== GÖRSEL AYARLAR ===")]
        [Tooltip("Void yaklaşma uyarısı başlangıç mesafesi")]
        [Range(3f, 10f)] public float VoidWarningDistance = 5f;
        
        [Tooltip("Ekran sarsıntısı yoğunluğu")]
        [Range(0.5f, 2f)] public float ScreenShakeMultiplier = 1f;

        /// <summary>
        /// Varsayılan ayarlarla yeni bir DifficultySettings oluştur
        /// </summary>
        public static DifficultySettings CreateDefault(DifficultyLevel level)
        {
            return level switch
            {
                DifficultyLevel.Easy => new DifficultySettings
                {
                    ID = "easy",
                    DisplayName = "EASY",
                    Description = "Relaxed gameplay. Perfect for beginners.",
                    ThemeColor = new Color(0.2f, 1f, 0.4f), // Yeşil
                    VoidSpeedMultiplier = 0.6f,
                    VoidStartDistance = 15f,
                    VoidAcceleration = 0.05f,
                    PlanetGapMultiplier = 0.8f,
                    PlanetDensity = 1.2f,
                    TrapPlanetChance = 0.05f,
                    BouncerPlanetChance = 0.2f,
                    MovingPlanetChance = 0f,
                    SparkSpeedMultiplier = 1.1f,
                    OrbitSpeedMultiplier = 0.9f,
                    LaunchPowerMultiplier = 1.1f,
                    ScoreMultiplier = 0.5f,
                    LootMultiplier = 0.8f,
                    TokenMultiplier = 0.5f,
                    PerfectLaunchWindow = 0.25f,
                    CatchRadiusBonus = 0.5f,
                    VoidWarningDistance = 8f,
                    ScreenShakeMultiplier = 0.7f
                },

                DifficultyLevel.Normal => new DifficultySettings
                {
                    ID = "normal",
                    DisplayName = "NORMAL",
                    Description = "Balanced challenge. The intended experience.",
                    ThemeColor = new Color(1f, 0.84f, 0f), // Altın
                    VoidSpeedMultiplier = 1f,
                    VoidStartDistance = 10f,
                    VoidAcceleration = 0.1f,
                    PlanetGapMultiplier = 1f,
                    PlanetDensity = 1f,
                    TrapPlanetChance = 0.12f,
                    BouncerPlanetChance = 0.15f,
                    MovingPlanetChance = 0.05f,
                    SparkSpeedMultiplier = 1f,
                    OrbitSpeedMultiplier = 1f,
                    LaunchPowerMultiplier = 1f,
                    ScoreMultiplier = 1f,
                    LootMultiplier = 1f,
                    TokenMultiplier = 1f,
                    PerfectLaunchWindow = 0.15f,
                    CatchRadiusBonus = 0f,
                    VoidWarningDistance = 5f,
                    ScreenShakeMultiplier = 1f
                },

                DifficultyLevel.Hard => new DifficultySettings
                {
                    ID = "hard",
                    DisplayName = "HARD",
                    Description = "For skilled players. The Void is hungry.",
                    ThemeColor = new Color(1f, 0.3f, 0.2f), // Kırmızı
                    VoidSpeedMultiplier = 1.4f,
                    VoidStartDistance = 8f,
                    VoidAcceleration = 0.15f,
                    PlanetGapMultiplier = 1.2f,
                    PlanetDensity = 0.85f,
                    TrapPlanetChance = 0.2f,
                    BouncerPlanetChance = 0.1f,
                    MovingPlanetChance = 0.1f,
                    SparkSpeedMultiplier = 0.95f,
                    OrbitSpeedMultiplier = 1.15f,
                    LaunchPowerMultiplier = 0.95f,
                    ScoreMultiplier = 2f,
                    LootMultiplier = 1.5f,
                    TokenMultiplier = 1.5f,
                    PerfectLaunchWindow = 0.1f,
                    CatchRadiusBonus = -0.2f,
                    VoidWarningDistance = 4f,
                    ScreenShakeMultiplier = 1.3f
                },

                DifficultyLevel.Expert => new DifficultySettings
                {
                    ID = "expert",
                    DisplayName = "EXPERT",
                    Description = "Only for veterans. No mercy.",
                    ThemeColor = new Color(0.8f, 0.2f, 1f), // Mor
                    VoidSpeedMultiplier = 1.8f,
                    VoidStartDistance = 6f,
                    VoidAcceleration = 0.2f,
                    PlanetGapMultiplier = 1.4f,
                    PlanetDensity = 0.7f,
                    TrapPlanetChance = 0.3f,
                    BouncerPlanetChance = 0.08f,
                    MovingPlanetChance = 0.15f,
                    SparkSpeedMultiplier = 0.9f,
                    OrbitSpeedMultiplier = 1.3f,
                    LaunchPowerMultiplier = 0.9f,
                    ScoreMultiplier = 3f,
                    LootMultiplier = 2f,
                    TokenMultiplier = 2f,
                    PerfectLaunchWindow = 0.08f,
                    CatchRadiusBonus = -0.3f,
                    VoidWarningDistance = 3f,
                    ScreenShakeMultiplier = 1.5f
                },

                DifficultyLevel.Nightmare => new DifficultySettings
                {
                    ID = "nightmare",
                    DisplayName = "NIGHTMARE",
                    Description = "Are you insane? Good luck.",
                    ThemeColor = new Color(0.1f, 0.05f, 0.15f), // Koyu mor
                    VoidSpeedMultiplier = 2.5f,
                    VoidStartDistance = 5f,
                    VoidAcceleration = 0.25f,
                    PlanetGapMultiplier = 1.6f,
                    PlanetDensity = 0.5f,
                    TrapPlanetChance = 0.4f,
                    BouncerPlanetChance = 0.05f,
                    MovingPlanetChance = 0.2f,
                    SparkSpeedMultiplier = 0.85f,
                    OrbitSpeedMultiplier = 1.5f,
                    LaunchPowerMultiplier = 0.85f,
                    ScoreMultiplier = 5f,
                    LootMultiplier = 3f,
                    TokenMultiplier = 3f,
                    PerfectLaunchWindow = 0.05f,
                    CatchRadiusBonus = -0.5f,
                    VoidWarningDistance = 2f,
                    ScreenShakeMultiplier = 2f
                },

                _ => new DifficultySettings()
            };
        }
    }
}