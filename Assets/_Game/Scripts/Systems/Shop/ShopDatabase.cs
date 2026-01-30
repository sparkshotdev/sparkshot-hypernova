// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Shop/ShopDatabase.cs
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace SparkShot.Systems.Shop
{
    [CreateAssetMenu(fileName = "ShopDatabase", menuName = "SparkShot/Shop/Database")]
    public class ShopDatabase : ScriptableObject
    {
        [Header("══════════════════════════════════════")]
        [Header("TÜM ÜRÜNLER")]
        [Header("══════════════════════════════════════")]

        public List<ShopItemData> allItems = new List<ShopItemData>();

        [Header("══════════════════════════════════════")]
        [Header("KATEGORİ BAŞLIKLARI")]
        [Header("══════════════════════════════════════")]

        public string sparkCoreTitle = "SPARK CORES";
        public string trailTitle = "COSMIC TRAILS";
        public string lumaSkinTitle = "LUMA SKINS";
        public string deathEffectTitle = "DEATH EFFECTS";
        public string specialTitle = "SPECIAL ITEMS";

        [Header("══════════════════════════════════════")]
        [Header("ÖNE ÇIKANLAR")]
        [Header("══════════════════════════════════════")]

        public List<ShopItemData> featuredItems = new List<ShopItemData>();

        // ═══════════════════════════════════════════════════════════════════
        // QUERY METHODS
        // ═══════════════════════════════════════════════════════════════════

        public ShopItemData GetItemById(string itemId)
        {
            return allItems.FirstOrDefault(i => i.itemId == itemId);
        }

        public List<ShopItemData> GetItemsByCategory(ShopCategory category)
        {
            return allItems.Where(i => i.category == category).ToList();
        }

        public List<ShopItemData> GetItemsByRarity(ItemRarity rarity)
        {
            return allItems.Where(i => i.rarity == rarity).ToList();
        }

        public string GetCategoryTitle(ShopCategory category)
        {
            return category switch
            {
                ShopCategory.SparkCore => sparkCoreTitle,
                ShopCategory.Trail => trailTitle,
                ShopCategory.LumaSkin => lumaSkinTitle,
                ShopCategory.DeathEffect => deathEffectTitle,
                ShopCategory.Special => specialTitle,
                _ => ""
            };
        }

        public List<ShopItemData> GetDefaultOwnedItems()
        {
            return allItems.Where(i => i.isDefaultOwned).ToList();
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Find All Items")]
        private void AutoFindItems()
        {
            allItems.Clear();
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ShopItemData");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                ShopItemData item = UnityEditor.AssetDatabase.LoadAssetAtPath<ShopItemData>(path);
                if (item != null && !allItems.Contains(item))
                {
                    allItems.Add(item);
                }
            }
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[ShopDatabase] {allItems.Count} item bulundu!");
        }
#endif
    }
}