// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Shop/ShopManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 2.0
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using SparkShot.Core;

namespace SparkShot.Systems.Shop
{
    // ═══════════════════════════════════════════════════════════════════════
    // EVENTS
    // ═══════════════════════════════════════════════════════════════════════

    public class ItemPurchasedEvent : GameEvent
    {
        public ShopItemData Item { get; set; }
    }

    public class ItemEquippedEvent : GameEvent
    {
        public ShopItemData Item { get; set; }
        public ShopCategory Category { get; set; }
    }

    public class ItemUnlockedEvent : GameEvent
    {
        public ShopItemData Item { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // SHOP MANAGER
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Ana mağaza yönetim sistemi.
    /// Satın alma, envanter, equipped items
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        private static ShopManager _instance;
        public static ShopManager Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("DATABASE")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private ShopDatabase _database;

        [Header("══════════════════════════════════════")]
        [Header("DEBUG")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private bool _showDebugLogs = true;
        [SerializeField] private bool _unlockAllItems = false;

        // ═══════════════════════════════════════════════════════════════════
        // PRIVATE
        // ═══════════════════════════════════════════════════════════════════

        private HashSet<string> _ownedItems = new HashSet<string>();
        private Dictionary<ShopCategory, string> _equippedItems = new Dictionary<ShopCategory, string>();

        // PlayerPrefs keys
        private const string KEY_OWNED = "Shop_OwnedItems";
        private const string KEY_EQUIPPED = "Shop_EquippedItems";

        // ═══════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ═══════════════════════════════════════════════════════════════════

        public ShopDatabase Database => _database;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            LoadInventory();
            InitializeDefaultItems();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ═══════════════════════════════════════════════════════════════════

        private void LoadInventory()
        {
            // Sahip olunan itemler
            string ownedData = PlayerPrefs.GetString(KEY_OWNED, "");
            if (!string.IsNullOrEmpty(ownedData))
            {
                string[] ids = ownedData.Split(',');
                _ownedItems = new HashSet<string>(ids.Where(s => !string.IsNullOrEmpty(s)));
            }

            // Equipped itemler
            string equippedData = PlayerPrefs.GetString(KEY_EQUIPPED, "");
            if (!string.IsNullOrEmpty(equippedData))
            {
                string[] pairs = equippedData.Split(';');
                foreach (string pair in pairs)
                {
                    string[] parts = pair.Split(':');
                    if (parts.Length == 2 && Enum.TryParse(parts[0], out ShopCategory cat))
                    {
                        _equippedItems[cat] = parts[1];
                    }
                }
            }

            if (_showDebugLogs)
                Debug.Log($"[Shop] ✅ Yüklendi: {_ownedItems.Count} sahip, {_equippedItems.Count} equipped");
        }

        private void InitializeDefaultItems()
        {
            if (_database == null) return;

            bool changed = false;

            // Default owned itemleri ekle
            foreach (var item in _database.GetDefaultOwnedItems())
            {
                if (!_ownedItems.Contains(item.itemId))
                {
                    _ownedItems.Add(item.itemId);
                    changed = true;

                    if (_showDebugLogs)
                        Debug.Log($"[Shop] 🎁 Varsayılan item eklendi: {item.displayName}");
                }
            }

            // Debug: Tüm itemleri aç
            if (_unlockAllItems)
            {
                foreach (var item in _database.allItems)
                {
                    if (!_ownedItems.Contains(item.itemId))
                    {
                        _ownedItems.Add(item.itemId);
                        changed = true;
                    }
                }
            }

            // Her kategoride en az bir equipped item olsun
            foreach (ShopCategory cat in Enum.GetValues(typeof(ShopCategory)))
            {
                if (!_equippedItems.ContainsKey(cat))
                {
                    var ownedInCategory = _database.GetItemsByCategory(cat)
                        .FirstOrDefault(i => _ownedItems.Contains(i.itemId));

                    if (ownedInCategory != null)
                    {
                        _equippedItems[cat] = ownedInCategory.itemId;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                SaveInventory();
            }
        }

        private void SaveInventory()
        {
            // Owned
            string ownedData = string.Join(",", _ownedItems);
            PlayerPrefs.SetString(KEY_OWNED, ownedData);

            // Equipped
            List<string> pairs = new List<string>();
            foreach (var kvp in _equippedItems)
            {
                pairs.Add($"{kvp.Key}:{kvp.Value}");
            }
            string equippedData = string.Join(";", pairs);
            PlayerPrefs.SetString(KEY_EQUIPPED, equippedData);

            PlayerPrefs.Save();
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - QUERY
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Item sahip olunuyor mu?
        /// </summary>
        public bool IsOwned(string itemId)
        {
            return _ownedItems.Contains(itemId);
        }

        /// <summary>
        /// Item equipped mi?
        /// </summary>
        public bool IsEquipped(string itemId)
        {
            return _equippedItems.ContainsValue(itemId);
        }

        /// <summary>
        /// Kategorideki equipped item'ı getir
        /// </summary>
        public ShopItemData GetEquippedItem(ShopCategory category)
        {
            if (_equippedItems.TryGetValue(category, out string itemId))
            {
                return _database?.GetItemById(itemId);
            }
            return null;
        }

        /// <summary>
        /// Tüm sahip olunan itemleri getir
        /// </summary>
        public List<ShopItemData> GetOwnedItems()
        {
            if (_database == null) return new List<ShopItemData>();
            return _database.allItems.Where(i => _ownedItems.Contains(i.itemId)).ToList();
        }

        /// <summary>
        /// Kategorideki sahip olunan itemleri getir
        /// </summary>
        public List<ShopItemData> GetOwnedItemsByCategory(ShopCategory category)
        {
            if (_database == null) return new List<ShopItemData>();
            return _database.GetItemsByCategory(category)
                .Where(i => _ownedItems.Contains(i.itemId)).ToList();
        }

        /// <summary>
        /// Item satın alınabilir mi?
        /// </summary>
        public bool CanPurchase(ShopItemData item)
        {
            if (item == null) return false;
            if (IsOwned(item.itemId)) return false;
            if (item.isLocked) return false;

            return CurrencyManager.HasInstance && 
                   CurrencyManager.Instance.HasEnough(item.currencyType, item.price);
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - PURCHASE
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Item satın al
        /// </summary>
        public bool PurchaseItem(string itemId)
        {
            var item = _database?.GetItemById(itemId);
            return PurchaseItem(item);
        }

        /// <summary>
        /// Item satın al
        /// </summary>
        public bool PurchaseItem(ShopItemData item)
        {
            if (item == null)
            {
                if (_showDebugLogs) Debug.LogWarning("[Shop] Item null!");
                return false;
            }

            if (IsOwned(item.itemId))
            {
                if (_showDebugLogs) Debug.Log($"[Shop] {item.displayName} zaten sahip!");
                return false;
            }

            if (item.isLocked)
            {
                if (_showDebugLogs) Debug.Log($"[Shop] {item.displayName} kilitli: {item.unlockRequirement}");
                return false;
            }

            if (!CurrencyManager.HasInstance)
            {
                if (_showDebugLogs) Debug.LogError("[Shop] CurrencyManager bulunamadı!");
                return false;
            }

            // Para harca
            if (!CurrencyManager.Instance.SpendCurrency(item.currencyType, item.price))
            {
                return false;
            }

            // Envantere ekle
            _ownedItems.Add(item.itemId);
            SaveInventory();

            // Event yayınla
            EventBus.Publish(new ItemPurchasedEvent { Item = item });

            if (_showDebugLogs)
                Debug.Log($"[Shop] ✅ Satın alındı: {item.displayName} ({item.price} {item.currencyType})");

            return true;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - EQUIP
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Item'ı kuşan
        /// </summary>
        public bool EquipItem(string itemId)
        {
            var item = _database?.GetItemById(itemId);
            return EquipItem(item);
        }

        /// <summary>
        /// Item'ı kuşan
        /// </summary>
        public bool EquipItem(ShopItemData item)
        {
            if (item == null)
            {
                if (_showDebugLogs) Debug.LogWarning("[Shop] Item null!");
                return false;
            }

            if (!IsOwned(item.itemId))
            {
                if (_showDebugLogs) Debug.Log($"[Shop] {item.displayName} sahip olunmuyor!");
                return false;
            }

            // Kuşan
            _equippedItems[item.category] = item.itemId;
            SaveInventory();

            // Event yayınla
            EventBus.Publish(new ItemEquippedEvent 
            { 
                Item = item, 
                Category = item.category 
            });

            if (_showDebugLogs)
                Debug.Log($"[Shop] ✅ Kuşanıldı: {item.displayName}");

            return true;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - UNLOCK
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Item kilidini aç (görevle kazanıldığında)
        /// </summary>
        public bool UnlockItem(string itemId)
        {
            var item = _database?.GetItemById(itemId);
            return UnlockItem(item);
        }

        /// <summary>
        /// Item kilidini aç
        /// </summary>
        public bool UnlockItem(ShopItemData item)
        {
            if (item == null) return false;
            if (IsOwned(item.itemId)) return false;

            _ownedItems.Add(item.itemId);
            SaveInventory();

            EventBus.Publish(new ItemUnlockedEvent { Item = item });

            if (_showDebugLogs)
                Debug.Log($"[Shop] 🔓 Kilit açıldı: {item.displayName}");

            return true;
        }

        // ═══════════════════════════════════════════════════════════════════
        // DEBUG
        // ═══════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
        [ContextMenu("Reset Inventory")]
        private void DebugResetInventory()
        {
            _ownedItems.Clear();
            _equippedItems.Clear();
            PlayerPrefs.DeleteKey(KEY_OWNED);
            PlayerPrefs.DeleteKey(KEY_EQUIPPED);
            PlayerPrefs.Save();
            InitializeDefaultItems();
            Debug.Log("[Shop] Envanter sıfırlandı!");
        }

        [ContextMenu("Unlock All Items")]
        private void DebugUnlockAll()
        {
            if (_database == null) return;
            foreach (var item in _database.allItems)
            {
                _ownedItems.Add(item.itemId);
            }
            SaveInventory();
            Debug.Log("[Shop] Tüm itemler açıldı!");
        }
#endif
    }
}