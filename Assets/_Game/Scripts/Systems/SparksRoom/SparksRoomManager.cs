// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/SparksRoom/SparksRoomManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0 (AAA Kalite - Tamamen Yeniden Yazıldı)
// AÇIKLAMA: Spark karakter koleksiyonu ve yönetimi
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using SparkShot.Core;
using SparkShot.Systems.Nexus; // ← NexusManager için gerekli!

namespace SparkShot.Systems.SparksRoom
{
    #region === ENUMS ===

    /// <summary>
    /// Spark kilit açma türleri
    /// </summary>
    public enum SparkUnlockType
    {
        Free = 0,           // Baştan açık
        StarDust = 1,       // StarDust ile satın al
        NexusTokens = 2,    // Nexus tokenleri ile satın al
        Achievement = 3,    // Achievement tamamla
        OdysseyProgress = 4,// Odyssey'de ilerleme
        SpecialEvent = 5    // Özel etkinlik
    }

    /// <summary>
    /// Spark rarity seviyeleri
    /// </summary>
    public enum SparkRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3,
        Mythic = 4
    }

    #endregion

    #region === SPARK DATA ===

    /// <summary>
    /// Tek bir Spark karakterinin tüm verileri
    /// </summary>
    [Serializable]
    public class SparkCharacterData
    {
        [Header("=== KİMLİK ===")]
        public string ID;
        public string DisplayName;
        [TextArea(2, 4)]
        public string Description;
        public SparkRarity Rarity;

        [Header("=== GÖRSELLER ===")]
        public Sprite Icon;
        public Sprite FullArt;
        public GameObject ModelPrefab;
        public RuntimeAnimatorController AnimatorController;

        [Header("=== RENKLER ===")]
        public Color PrimaryColor = Color.cyan;
        public Color SecondaryColor = Color.white;
        public Color TrailColor = Color.cyan;
        public Color GlowColor = Color.cyan;

        [Header("=== STATS ===")]
        [Range(0.5f, 2.0f)] public float SpeedMultiplier = 1f;
        [Range(0.5f, 2.0f)] public float PowerMultiplier = 1f;
        [Range(0.5f, 2.0f)] public float OrbitSpeedMultiplier = 1f;
        [Range(0.5f, 2.0f)] public float ComboMultiplier = 1f;

        [Header("=== KİLİT AÇMA ===")]
        public SparkUnlockType UnlockType;
        public int UnlockCost;
        public string UnlockRequirementID; // Achievement ID veya Odyssey Level ID

        [Header("=== ÖZEL YETENEKLER (Gelecek) ===")]
        public bool HasSpecialAbility;
        public string AbilityName;
        [TextArea(1, 2)]
        public string AbilityDescription;

        // === CONSTRUCTOR ===
        public SparkCharacterData()
        {
            ID = "spark_" + Guid.NewGuid().ToString().Substring(0, 6);
            SpeedMultiplier = 1f;
            PowerMultiplier = 1f;
            OrbitSpeedMultiplier = 1f;
            ComboMultiplier = 1f;
        }

        public SparkCharacterData(string id, string name, string desc, SparkRarity rarity,
            Color primary, Color trail, SparkUnlockType unlockType = SparkUnlockType.Free, int cost = 0)
        {
            ID = id;
            DisplayName = name;
            Description = desc;
            Rarity = rarity;
            PrimaryColor = primary;
            SecondaryColor = Color.white;
            TrailColor = trail;
            GlowColor = primary;
            UnlockType = unlockType;
            UnlockCost = cost;
            SpeedMultiplier = 1f;
            PowerMultiplier = 1f;
            OrbitSpeedMultiplier = 1f;
            ComboMultiplier = 1f;
        }

        /// <summary>
        /// Rarity'ye göre renk döndür (UI için)
        /// </summary>
        public Color GetRarityColor()
        {
            return Rarity switch
            {
                SparkRarity.Common => new Color(0.7f, 0.7f, 0.7f),
                SparkRarity.Rare => new Color(0.2f, 0.6f, 1f),
                SparkRarity.Epic => new Color(0.7f, 0.3f, 1f),
                SparkRarity.Legendary => new Color(1f, 0.8f, 0.2f),
                SparkRarity.Mythic => new Color(1f, 0.3f, 0.5f),
                _ => Color.white
            };
        }
    }

    #endregion

    #region === EVENTS ===

    /// <summary>
    /// Spark unlock edildiğinde
    /// </summary>
    public class SparkUnlockedEvent : GameEvent
    {
        public string SparkID { get; private set; }
        public string SparkName { get; private set; }
        public SparkRarity Rarity { get; private set; }

        public SparkUnlockedEvent(string id, string name, SparkRarity rarity)
        {
            SparkID = id;
            SparkName = name;
            Rarity = rarity;
        }
    }

    /// <summary>
    /// Spark equip edildiğinde
    /// </summary>
    public class SparkEquippedEvent : GameEvent
    {
        public string SparkID { get; private set; }
        public string SparkName { get; private set; }
        public SparkCharacterData SparkData { get; private set; }

        public SparkEquippedEvent(string id, string name, SparkCharacterData data)
        {
            SparkID = id;
            SparkName = name;
            SparkData = data;
        }
    }

    #endregion

    #region === SAVE DATA ===

    /// <summary>
    /// SparksRoom save verisi
    /// </summary>
    [Serializable]
    public class SparksRoomSaveData
    {
        public List<string> UnlockedSparkIDs = new List<string>();
        public string EquippedSparkID;
        public int TotalStarDust;
    }

    #endregion

    /// <summary>
    /// SPARKS ROOM MANAGER
    /// 
    /// Sorumluluklar:
    /// → Spark karakter koleksiyonu yönetimi
    /// → Kilit açma sistemi (StarDust, NexusTokens, Achievement, Odyssey)
    /// → Kuşanma sistemi
    /// → Aktif Spark'ın oyuncuya uygulanması
    /// → Kaydetme/Yükleme
    /// </summary>
    public class SparksRoomManager : Singleton<SparksRoomManager>
    {
        #region === SERIALIZED FIELDS ===

        [Header("=== SPARK KOLEKSİYONU ===")]
        [SerializeField] private List<SparkCharacterData> _allSparks = new List<SparkCharacterData>();

        [Header("=== AKTİF SPARK ===")]
        [SerializeField] private SparkCharacterData _equippedSpark;

        [Header("=== PARA BİRİMLERİ ===")]
        [SerializeField] private int _starDust = 0;

        [Header("=== AYARLAR ===")]
        [SerializeField] private bool _enableDebugLogs = true;
        [SerializeField] private bool _autoApplyOnGameStart = true;

        #endregion

        #region === PRIVATE FIELDS ===

        private HashSet<string> _unlockedSparkIDs = new HashSet<string>();
        private bool _isInitialized = false;

        // Save Keys
        private const string SAVE_KEY = "SparksRoomSaveData_v2";
        private const string STARDUST_KEY = "TotalStarDust";

        #endregion

        #region === PROPERTIES ===

        public IReadOnlyList<SparkCharacterData> AllSparks => _allSparks;
        public SparkCharacterData EquippedSpark => _equippedSpark;
        public int StarDust => _starDust;
        public bool IsInitialized => _isInitialized;

        public int UnlockedSparkCount => _unlockedSparkIDs.Count;
        public int TotalSparkCount => _allSparks.Count;

        #endregion

        #region === INITIALIZATION ===

        protected override void OnSingletonAwake()
        {
            if (_allSparks.Count == 0)
            {
                CreateDefaultSparks();
            }

            LoadData();
            SubscribeToEvents();
            _isInitialized = true;

            Log($"Initialized - {_unlockedSparkIDs.Count}/{_allSparks.Count} sparks unlocked, StarDust: {_starDust}");
        }

        protected override void OnDestroy()
        {
            UnsubscribeFromEvents();
            SaveData();
            base.OnDestroy();
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
        }

        #endregion

        #region === DEFAULT SPARKS ===

        private void CreateDefaultSparks()
        {
            _allSparks.Clear();

            // === COMMON SPARKS ===
            
            // Nova - Başlangıç karakteri
            var nova = new SparkCharacterData(
                "spark_nova", "Nova", 
                "The original Spark. Balanced and reliable. Your journey begins here.",
                SparkRarity.Common,
                new Color(0f, 0.9f, 1f), new Color(0f, 0.7f, 1f),
                SparkUnlockType.Free, 0);
            _allSparks.Add(nova);

            // === RARE SPARKS ===

            // Blaze - Hız odaklı
            var blaze = new SparkCharacterData(
                "spark_blaze", "Blaze",
                "Fast and furious. Higher speed, lower power. For those who like to live dangerously.",
                SparkRarity.Rare,
                new Color(1f, 0.4f, 0.1f), new Color(1f, 0.6f, 0.2f),
                SparkUnlockType.StarDust, 500);
            blaze.SpeedMultiplier = 1.3f;
            blaze.PowerMultiplier = 0.85f;
            blaze.OrbitSpeedMultiplier = 1.2f;
            _allSparks.Add(blaze);

            // Frost - Yavaş ama güçlü
            var frost = new SparkCharacterData(
                "spark_frost", "Frost",
                "Cool and calculated. Slower but with enhanced combo potential.",
                SparkRarity.Rare,
                new Color(0.7f, 0.95f, 1f), new Color(0.5f, 0.8f, 1f),
                SparkUnlockType.StarDust, 500);
            frost.SpeedMultiplier = 0.9f;
            frost.PowerMultiplier = 1.0f;
            frost.ComboMultiplier = 1.25f;
            _allSparks.Add(frost);

            // === EPIC SPARKS ===

            // Titan - Tank karakteri
            var titan = new SparkCharacterData(
                "spark_titan", "Titan",
                "Heavy hitter. Maximum power, slower movement. Crushes everything in its path.",
                SparkRarity.Epic,
                new Color(0.8f, 0.8f, 0.9f), new Color(0.6f, 0.6f, 0.8f),
                SparkUnlockType.StarDust, 1000);
            titan.SpeedMultiplier = 0.8f;
            titan.PowerMultiplier = 1.5f;
            titan.OrbitSpeedMultiplier = 0.85f;
            _allSparks.Add(titan);

            // Phantom - Gizemli karakter
            var phantom = new SparkCharacterData(
                "spark_phantom", "Phantom",
                "The shadow walker. Faster orbits, unpredictable power. Masters the art of surprise.",
                SparkRarity.Epic,
                new Color(0.5f, 0.1f, 0.8f), new Color(0.7f, 0.2f, 1f),
                SparkUnlockType.NexusTokens, 200);
            phantom.SpeedMultiplier = 1.1f;
            phantom.PowerMultiplier = 1.15f;
            phantom.OrbitSpeedMultiplier = 1.4f;
            _allSparks.Add(phantom);

            // Emerald - Achievement karakteri
            var emerald = new SparkCharacterData(
                "spark_emerald", "Emerald",
                "Born from perfection. Unlocked by mastering the art of perfect launches.",
                SparkRarity.Epic,
                new Color(0.2f, 1f, 0.5f), new Color(0.1f, 0.8f, 0.4f),
                SparkUnlockType.Achievement, 0);
            emerald.UnlockRequirementID = "ach_perfect_master";
            emerald.SpeedMultiplier = 1.1f;
            emerald.PowerMultiplier = 1.1f;
            emerald.ComboMultiplier = 1.15f;
            _allSparks.Add(emerald);

            // === LEGENDARY SPARKS ===

            // Aurum - Altın karakter
            var aurum = new SparkCharacterData(
                "spark_aurum", "Aurum",
                "The golden champion. Perfectly balanced, beautifully rare. Worth every StarDust.",
                SparkRarity.Legendary,
                new Color(1f, 0.84f, 0f), new Color(1f, 0.9f, 0.3f),
                SparkUnlockType.StarDust, 2500);
            aurum.SpeedMultiplier = 1.15f;
            aurum.PowerMultiplier = 1.15f;
            aurum.OrbitSpeedMultiplier = 1.15f;
            aurum.ComboMultiplier = 1.15f;
            _allSparks.Add(aurum);

            // Nebula - Odyssey karakteri
            var nebula = new SparkCharacterData(
                "spark_nebula", "Nebula",
                "Forged in the heart of a dying star. Complete the Nebula Cradle to claim this cosmic entity.",
                SparkRarity.Legendary,
                new Color(1f, 0.4f, 0.7f), new Color(1f, 0.5f, 0.8f),
                SparkUnlockType.OdysseyProgress, 0);
            nebula.UnlockRequirementID = "galaxy_nebula_complete";
            nebula.SpeedMultiplier = 1.2f;
            nebula.PowerMultiplier = 1.2f;
            nebula.OrbitSpeedMultiplier = 1.1f;
            _allSparks.Add(nebula);

            // === MYTHIC SPARKS ===

            // Umbra - Void karakteri
            var umbra = new SparkCharacterData(
                "spark_umbra", "Umbra",
                "Born from the Void itself. Conquer the Void Expanse to tame this ancient darkness.",
                SparkRarity.Mythic,
                new Color(0.15f, 0.05f, 0.2f), new Color(0.4f, 0.1f, 0.5f),
                SparkUnlockType.OdysseyProgress, 0);
            umbra.UnlockRequirementID = "galaxy_void_complete";
            umbra.SpeedMultiplier = 1.25f;
            umbra.PowerMultiplier = 1.25f;
            umbra.OrbitSpeedMultiplier = 1.1f;
            umbra.ComboMultiplier = 1.2f;
            umbra.HasSpecialAbility = true;
            umbra.AbilityName = "Void Walk";
            umbra.AbilityDescription = "Briefly become immune to Void damage";
            _allSparks.Add(umbra);

            // Hypernova - Ultimate karakter
            var hypernova = new SparkCharacterData(
                "spark_hypernova", "Hypernova",
                "The ultimate Spark. Born when a star explodes with the force of a billion suns. Only the most dedicated will unlock this power.",
                SparkRarity.Mythic,
                new Color(1f, 1f, 1f), new Color(1f, 0.9f, 0.7f),
                SparkUnlockType.Achievement, 0);
            hypernova.UnlockRequirementID = "ach_hypernova_master";
            hypernova.SpeedMultiplier = 1.3f;
            hypernova.PowerMultiplier = 1.3f;
            hypernova.OrbitSpeedMultiplier = 1.2f;
            hypernova.ComboMultiplier = 1.3f;
            hypernova.HasSpecialAbility = true;
            hypernova.AbilityName = "Supernova Burst";
            hypernova.AbilityDescription = "Explosive launch that clears nearby obstacles";
            _allSparks.Add(hypernova);

            Log($"Created {_allSparks.Count} default sparks");
        }

        #endregion

        #region === UNLOCK SYSTEM ===

        /// <summary>
        /// Spark'ın açık olup olmadığını kontrol et
        /// </summary>
        public bool IsSparkUnlocked(string sparkID)
        {
            SparkCharacterData spark = GetSparkByID(sparkID);
            if (spark == null) return false;
            
            // Free olanlar her zaman açık
            if (spark.UnlockType == SparkUnlockType.Free) return true;
            
            return _unlockedSparkIDs.Contains(sparkID);
        }

        /// <summary>
        /// Spark'ı satın almayı dene
        /// </summary>
        public SparkPurchaseResult TryUnlockSpark(string sparkID)
        {
            SparkCharacterData spark = GetSparkByID(sparkID);
            if (spark == null)
            {
                return new SparkPurchaseResult(false, "Spark not found");
            }

            if (IsSparkUnlocked(sparkID))
            {
                return new SparkPurchaseResult(false, "Already unlocked");
            }

            // Kilit açma türüne göre işlem
            switch (spark.UnlockType)
            {
                case SparkUnlockType.Free:
                    return UnlockSparkInternal(spark, "Free unlock");

                case SparkUnlockType.StarDust:
                    return TryUnlockWithStarDust(spark);

                case SparkUnlockType.NexusTokens:
                    return TryUnlockWithNexusTokens(spark);

                case SparkUnlockType.Achievement:
                    return new SparkPurchaseResult(false, $"Requires achievement: {spark.UnlockRequirementID}");

                case SparkUnlockType.OdysseyProgress:
                    return new SparkPurchaseResult(false, $"Requires Odyssey progress: {spark.UnlockRequirementID}");

                case SparkUnlockType.SpecialEvent:
                    return new SparkPurchaseResult(false, "Requires special event participation");

                default:
                    return new SparkPurchaseResult(false, "Unknown unlock type");
            }
        }

        private SparkPurchaseResult TryUnlockWithStarDust(SparkCharacterData spark)
        {
            if (_starDust < spark.UnlockCost)
            {
                return new SparkPurchaseResult(false, 
                    $"Not enough StarDust. Need {spark.UnlockCost}, have {_starDust}");
            }

            _starDust -= spark.UnlockCost;
            SaveStarDust();
            
            return UnlockSparkInternal(spark, "StarDust purchase");
        }

        private SparkPurchaseResult TryUnlockWithNexusTokens(SparkCharacterData spark)
        {
            // NexusManager kontrolü - Güvenli erişim
            if (!NexusManager.HasInstance)
            {
                return new SparkPurchaseResult(false, "Nexus system not available");
            }

            if (!NexusManager.Instance.HasEnoughTokens(spark.UnlockCost))
            {
                return new SparkPurchaseResult(false, 
                    $"Not enough Nexus Tokens. Need {spark.UnlockCost}");
            }

            if (!NexusManager.Instance.SpendTokens(spark.UnlockCost, $"Spark: {spark.DisplayName}"))
            {
                return new SparkPurchaseResult(false, "Token transaction failed");
            }

            return UnlockSparkInternal(spark, "NexusTokens purchase");
        }

        /// <summary>
        /// Achievement veya Odyssey ile kilit aç (dışarıdan çağrılır)
        /// </summary>
        public bool UnlockSparkByRequirement(string requirementID)
        {
            var spark = _allSparks.Find(s => s.UnlockRequirementID == requirementID);
            if (spark == null) return false;

            if (IsSparkUnlocked(spark.ID)) return false;

            UnlockSparkInternal(spark, $"Requirement: {requirementID}");
            return true;
        }

        private SparkPurchaseResult UnlockSparkInternal(SparkCharacterData spark, string reason)
        {
            _unlockedSparkIDs.Add(spark.ID);
            SaveData();

            EventBus.Publish(new SparkUnlockedEvent(spark.ID, spark.DisplayName, spark.Rarity));
            
            Log($"Spark unlocked: {spark.DisplayName} ({spark.Rarity}) - {reason}");

            return new SparkPurchaseResult(true, "Success", spark);
        }

        #endregion

        #region === EQUIP SYSTEM ===

        /// <summary>
        /// Spark'ı kuşan
        /// </summary>
        public bool EquipSpark(string sparkID)
        {
            if (!IsSparkUnlocked(sparkID))
            {
                Log($"Cannot equip locked spark: {sparkID}");
                return false;
            }

            SparkCharacterData spark = GetSparkByID(sparkID);
            if (spark == null)
            {
                Log($"Spark not found: {sparkID}");
                return false;
            }

            // Zaten kuşanılmışsa
            if (_equippedSpark != null && _equippedSpark.ID == sparkID)
            {
                Log($"Spark already equipped: {spark.DisplayName}");
                return true;
            }

            _equippedSpark = spark;
            SaveData();

            EventBus.Publish(new SparkEquippedEvent(spark.ID, spark.DisplayName, spark));

            // Oyun içindeyse hemen uygula
            if (_autoApplyOnGameStart)
            {
                ApplySparkToActivePlayer();
            }

            Log($"Spark equipped: {spark.DisplayName}");
            return true;
        }

        /// <summary>
        /// Aktif Spark'ı oyuncuya uygula
        /// </summary>
        public void ApplySparkToActivePlayer()
        {
            if (_equippedSpark == null)
            {
                Log("No spark equipped to apply");
                return;
            }

            var sparkController = FindFirstObjectByType<Gameplay.SparkController>();
            if (sparkController == null)
            {
                Log("SparkController not found in scene");
                return;
            }

            ApplySparkVisuals(sparkController);
            ApplySparkStats(sparkController);

            Log($"Applied spark to player: {_equippedSpark.DisplayName}");
        }

        private void ApplySparkVisuals(Gameplay.SparkController sparkController)
        {
            // Ana renk
            var spriteRenderer = sparkController.GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _equippedSpark.PrimaryColor;
            }

            // Trail rengi
            var trail = sparkController.GetComponentInChildren<TrailRenderer>();
            if (trail != null)
            {
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new GradientColorKey[]
                    {
                        new GradientColorKey(_equippedSpark.TrailColor, 0f),
                        new GradientColorKey(_equippedSpark.TrailColor * 0.5f, 0.5f),
                        new GradientColorKey(_equippedSpark.TrailColor * 0.2f, 1f)
                    },
                    new GradientAlphaKey[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(0.6f, 0.5f),
                        new GradientAlphaKey(0f, 1f)
                    }
                );
                trail.colorGradient = gradient;
            }

            // Glow efekti (varsa)
            var glowRenderer = sparkController.transform.Find("Glow")?.GetComponent<SpriteRenderer>();
            if (glowRenderer != null)
            {
                Color glowColor = _equippedSpark.GlowColor;
                glowColor.a = 0.4f;
                glowRenderer.color = glowColor;
            }

            // Model değişimi (varsa)
            if (_equippedSpark.ModelPrefab != null)
            {
                // TODO: Model swap sistemi
            }
        }

        private void ApplySparkStats(Gameplay.SparkController sparkController)
        {
            // SparkController'da stat multiplier'lar varsa uygula
            // Bu, SparkController'ın tasarımına bağlı
            
            // Örnek: sparkController.SetMultipliers(_equippedSpark.SpeedMultiplier, ...);
        }

        #endregion

        #region === STARDUST ===

        /// <summary>
        /// StarDust ekle
        /// </summary>
        public void AddStarDust(int amount)
        {
            if (amount <= 0) return;
            
            _starDust += amount;
            SaveStarDust();
            
            Log($"StarDust added: +{amount} | Total: {_starDust}");
        }

        /// <summary>
        /// StarDust harca
        /// </summary>
        public bool SpendStarDust(int amount)
        {
            if (amount <= 0) return false;
            if (_starDust < amount) return false;

            _starDust -= amount;
            SaveStarDust();
            
            Log($"StarDust spent: -{amount} | Remaining: {_starDust}");
            return true;
        }

        private void SaveStarDust()
        {
            PlayerPrefs.SetInt(STARDUST_KEY, _starDust);
            PlayerPrefs.Save();
        }

        #endregion

        #region === QUERIES ===

        /// <summary>
        /// ID ile Spark bul
        /// </summary>
        public SparkCharacterData GetSparkByID(string sparkID)
        {
            return _allSparks.Find(s => s.ID == sparkID);
        }

        /// <summary>
        /// Açık Spark'ları getir
        /// </summary>
        public List<SparkCharacterData> GetUnlockedSparks()
        {
            return _allSparks.Where(s => IsSparkUnlocked(s.ID)).ToList();
        }

        /// <summary>
        /// Kilitli Spark'ları getir
        /// </summary>
        public List<SparkCharacterData> GetLockedSparks()
        {
            return _allSparks.Where(s => !IsSparkUnlocked(s.ID)).ToList();
        }

        /// <summary>
        /// Belirli rarity'deki Spark'ları getir
        /// </summary>
        public List<SparkCharacterData> GetSparksByRarity(SparkRarity rarity)
        {
            return _allSparks.Where(s => s.Rarity == rarity).ToList();
        }

        /// <summary>
        /// Satın alınabilir Spark'ları getir (StarDust veya NexusTokens)
        /// </summary>
        public List<SparkCharacterData> GetPurchasableSparks()
        {
            return _allSparks.Where(s => 
                !IsSparkUnlocked(s.ID) && 
                (s.UnlockType == SparkUnlockType.StarDust || s.UnlockType == SparkUnlockType.NexusTokens)
            ).ToList();
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Playing && _autoApplyOnGameStart)
            {
                // Oyun başladığında Spark'ı uygula (biraz gecikmeyle)
                Invoke(nameof(ApplySparkToActivePlayer), 0.1f);
            }
        }

        private void OnLootCollected(LootCollectedEvent evt)
        {
            if (evt.Type == LootType.StarDust)
            {
                AddStarDust(evt.Amount);
            }
        }

        #endregion

        #region === SAVE / LOAD ===

        private void SaveData()
        {
            try
            {
                SparksRoomSaveData saveData = new SparksRoomSaveData
                {
                    UnlockedSparkIDs = _unlockedSparkIDs.ToList(),
                    EquippedSparkID = _equippedSpark?.ID ?? "spark_nova",
                    TotalStarDust = _starDust
                };

                string json = JsonUtility.ToJson(saveData, true);
                PlayerPrefs.SetString(SAVE_KEY, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SparksRoomManager] Save failed: {ex.Message}");
            }
        }

        private void LoadData()
        {
            try
            {
                // StarDust yükle
                _starDust = PlayerPrefs.GetInt(STARDUST_KEY, 0);

                // Varsayılan olarak Free olanları aç
                foreach (var spark in _allSparks.Where(s => s.UnlockType == SparkUnlockType.Free))
                {
                    _unlockedSparkIDs.Add(spark.ID);
                }

                // Kayıtlı veriyi yükle
                if (PlayerPrefs.HasKey(SAVE_KEY))
                {
                    string json = PlayerPrefs.GetString(SAVE_KEY);
                    SparksRoomSaveData saveData = JsonUtility.FromJson<SparksRoomSaveData>(json);

                    if (saveData.UnlockedSparkIDs != null)
                    {
                        foreach (string id in saveData.UnlockedSparkIDs)
                        {
                            _unlockedSparkIDs.Add(id);
                        }
                    }

                    // StarDust'ı save'den de al (hangisi büyükse)
                    _starDust = Mathf.Max(_starDust, saveData.TotalStarDust);

                    // Equipped Spark'ı yükle
                    string equippedID = saveData.EquippedSparkID;
                    if (!string.IsNullOrEmpty(equippedID))
                    {
                        _equippedSpark = GetSparkByID(equippedID);
                    }
                }

                // Equipped Spark yoksa varsayılanı seç
                if (_equippedSpark == null)
                {
                    _equippedSpark = _allSparks.FirstOrDefault(s => s.UnlockType == SparkUnlockType.Free)
                                    ?? _allSparks.FirstOrDefault();
                }

                Log($"Data loaded - Unlocked: {_unlockedSparkIDs.Count}, Equipped: {_equippedSpark?.DisplayName}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SparksRoomManager] Load failed: {ex.Message}");
                
                // Fallback
                _equippedSpark = _allSparks.FirstOrDefault();
            }
        }

        /// <summary>
        /// Tüm verileri sil (DEBUG)
        /// </summary>
        [ContextMenu("🗑️ Clear All Data")]
        public void ClearAllData()
        {
            _unlockedSparkIDs.Clear();
            _starDust = 0;
            
            // Free olanları tekrar aç
            foreach (var spark in _allSparks.Where(s => s.UnlockType == SparkUnlockType.Free))
            {
                _unlockedSparkIDs.Add(spark.ID);
            }

            _equippedSpark = _allSparks.FirstOrDefault();

            PlayerPrefs.DeleteKey(SAVE_KEY);
            PlayerPrefs.DeleteKey(STARDUST_KEY);
            PlayerPrefs.Save();

            Log("All data cleared!");
        }

        #endregion

        #region === DEBUG ===

        private void Log(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[SparksRoomManager] {message}");
            }
        }

        [ContextMenu("💰 Add 1000 StarDust (Debug)")]
        private void DebugAdd1000StarDust()
        {
            AddStarDust(1000);
        }

        [ContextMenu("🔓 Unlock All Sparks (Debug)")]
        private void DebugUnlockAllSparks()
        {
            foreach (var spark in _allSparks)
            {
                _unlockedSparkIDs.Add(spark.ID);
            }
            SaveData();
            Log("All sparks unlocked!");
        }

        [ContextMenu("📋 Log Status")]
        private void DebugLogStatus()
        {
            Debug.Log($"=== SPARKS ROOM STATUS ===");
            Debug.Log($"StarDust: {_starDust}");
            Debug.Log($"Unlocked: {_unlockedSparkIDs.Count}/{_allSparks.Count}");
            Debug.Log($"Equipped: {_equippedSpark?.DisplayName ?? "None"}");
            
            foreach (var spark in _allSparks)
            {
                string status = IsSparkUnlocked(spark.ID) ? "✓" : "✗";
                Debug.Log($"  {status} {spark.DisplayName} ({spark.Rarity}) - {spark.UnlockType}");
            }
        }

        #endregion
    }

    #region === HELPER CLASSES ===

    /// <summary>
    /// Spark satın alma sonucu
    /// </summary>
    public struct SparkPurchaseResult
    {
        public bool Success;
        public string Message;
        public SparkCharacterData UnlockedSpark;

        public SparkPurchaseResult(bool success, string message, SparkCharacterData spark = null)
        {
            Success = success;
            Message = message;
            UnlockedSpark = spark;
        }
    }

    #endregion
}