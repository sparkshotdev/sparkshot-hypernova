// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Shop/ShopItemData.cs
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;

namespace SparkShot.Systems.Shop
{
    // ═══════════════════════════════════════════════════════════════════════
    // ENUMS
    // ═══════════════════════════════════════════════════════════════════════

    public enum ShopCategory
    {
        SparkCore = 0,      // Spark görünümü
        Trail = 1,          // İz efekti
        LumaSkin = 2,       // Luma görünümü
        DeathEffect = 3,    // Ölüm efekti
        Special = 4         // Özel itemler
    }

    public enum ItemRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    // ═══════════════════════════════════════════════════════════════════════
    // SHOP ITEM DATA
    // ═══════════════════════════════════════════════════════════════════════

    [CreateAssetMenu(fileName = "NewShopItem", menuName = "SparkShot/Shop/Item")]
    public class ShopItemData : ScriptableObject
    {
        [Header("══════════════════════════════════════")]
        [Header("TEMEL BİLGİLER")]
        [Header("══════════════════════════════════════")]

        public string itemId;
        public string displayName;
        [TextArea(2, 4)]
        public string description;
        public ShopCategory category;
        public ItemRarity rarity;

        [Header("══════════════════════════════════════")]
        [Header("GÖRSELLER")]
        [Header("══════════════════════════════════════")]

        public Sprite icon;
        public Sprite previewImage;
        public Color primaryColor = Color.cyan;
        public Color secondaryColor = Color.white;

        [Header("══════════════════════════════════════")]
        [Header("FİYAT")]
        [Header("══════════════════════════════════════")]

        public CurrencyType currencyType = CurrencyType.StarDust;
        public int price = 100;

        [Header("══════════════════════════════════════")]
        [Header("KİLİT DURUMU")]
        [Header("══════════════════════════════════════")]

        public bool isDefaultOwned = false;
        public bool isLocked = false;
        [TextArea(1, 2)]
        public string unlockRequirement;

        [Header("══════════════════════════════════════")]
        [Header("PREFABLAR")]
        [Header("══════════════════════════════════════")]

        public GameObject sparkPrefab;          // SparkCore için
        public GameObject trailPrefab;          // Trail için
        public GameObject lumaPrefab;           // Luma için
        public GameObject deathEffectPrefab;    // Death effect için

        [Header("══════════════════════════════════════")]
        [Header("TRAIL AYARLARI")]
        [Header("══════════════════════════════════════")]

        public Gradient trailGradient;
        public float trailWidth = 0.3f;
        public float trailTime = 0.5f;

        // ═══════════════════════════════════════════════════════════════════
        // HELPER METHODS
        // ═══════════════════════════════════════════════════════════════════

        public Color GetRarityColor()
        {
            return rarity switch
            {
                ItemRarity.Common => new Color(0.7f, 0.7f, 0.7f),      // Gri
                ItemRarity.Rare => new Color(0.2f, 0.6f, 1f),          // Mavi
                ItemRarity.Epic => new Color(0.8f, 0.2f, 1f),          // Mor
                ItemRarity.Legendary => new Color(1f, 0.8f, 0.2f),     // Altın
                _ => Color.white
            };
        }

        public string GetRarityName()
        {
            return rarity switch
            {
                ItemRarity.Common => "Yaygın",
                ItemRarity.Rare => "Nadir",
                ItemRarity.Epic => "Destansı",
                ItemRarity.Legendary => "Efsanevi",
                _ => ""
            };
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(itemId))
            {
                itemId = name.ToLower().Replace(" ", "_");
            }
        }
#endif
    }
}