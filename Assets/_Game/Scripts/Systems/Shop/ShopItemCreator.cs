// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Editor/ShopItemCreator.cs
// VERSİYON: 2.0 (Klasör hatası düzeltildi)
// ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using SparkShot.Systems.Shop;
using System.IO;

namespace SparkShot.Editor
{
    public class ShopItemCreator : EditorWindow
    {
        [MenuItem("SparkShot/Shop/1. Create Default Items")]
        public static void CreateDefaultItems()
        {
            // Ana klasörleri oluştur
            CreateFolderStructure();

            string basePath = "Assets/_Game/Data/Shop/Items/";

            // === SPARK CORES ===
            CreateItem(basePath + "SparkCores/", "core_cosmic_blue", "Cosmic Blue", 
                "Klasik mavi kıvılcım. Evrenin enerjisiyle dolu.", 
                ShopCategory.SparkCore, ItemRarity.Common, 
                CurrencyType.StarDust, 0, true, Color.cyan);

            CreateItem(basePath + "SparkCores/", "core_phoenix_flame", "Phoenix Flame", 
                "Ateşten doğan kıvılcım. Yeniden doğuşun sembolü.", 
                ShopCategory.SparkCore, ItemRarity.Rare, 
                CurrencyType.StarDust, 200, false, new Color(1f, 0.4f, 0f));

            CreateItem(basePath + "SparkCores/", "core_frozen_star", "Frozen Star", 
                "Buzdan yapılmış soğuk güzellik.", 
                ShopCategory.SparkCore, ItemRarity.Rare, 
                CurrencyType.StarDust, 250, false, new Color(0.6f, 0.9f, 1f));

            CreateItem(basePath + "SparkCores/", "core_void_walker", "Void Walker", 
                "Karanlığın efendisi. Boşluktan güç alır.", 
                ShopCategory.SparkCore, ItemRarity.Epic, 
                CurrencyType.StarDust, 500, false, new Color(0.5f, 0f, 0.8f));

            CreateItem(basePath + "SparkCores/", "core_golden_nova", "Golden Nova", 
                "Saf altından yapılmış efsanevi kıvılcım.", 
                ShopCategory.SparkCore, ItemRarity.Legendary, 
                CurrencyType.NebulaShard, 100, false, new Color(1f, 0.85f, 0f));

            // === TRAILS ===
            CreateItem(basePath + "Trails/", "trail_stardust", "Stardust Trail", 
                "Klasik yıldız tozu izi.", 
                ShopCategory.Trail, ItemRarity.Common, 
                CurrencyType.StarDust, 0, true, Color.cyan);

            CreateItem(basePath + "Trails/", "trail_rainbow", "Rainbow Streak", 
                "Gökkuşağının tüm renkleri ardında.", 
                ShopCategory.Trail, ItemRarity.Rare, 
                CurrencyType.StarDust, 300, false, Color.white);

            CreateItem(basePath + "Trails/", "trail_blazing", "Blazing Tail", 
                "Arkanda ateş bırak.", 
                ShopCategory.Trail, ItemRarity.Rare, 
                CurrencyType.StarDust, 350, false, new Color(1f, 0.3f, 0f));

            CreateItem(basePath + "Trails/", "trail_neon", "Neon Dreams", 
                "Cyberpunk esintili neon iz.", 
                ShopCategory.Trail, ItemRarity.Epic, 
                CurrencyType.StarDust, 450, false, Color.magenta);

            // === LUMA SKINS ===
            CreateItem(basePath + "Lumas/", "luma_classic", "Classic Luma", 
                "Sadık yoldaşın. Her zaman yanında.", 
                ShopCategory.LumaSkin, ItemRarity.Common, 
                CurrencyType.StarDust, 0, true, Color.yellow);

            CreateItem(basePath + "Lumas/", "luma_pirate", "Captain Luma", 
                "Arrrr! Korsan şapkalı cesur yoldaş.", 
                ShopCategory.LumaSkin, ItemRarity.Rare, 
                CurrencyType.StarDust, 400, false, new Color(0.3f, 0.2f, 0.1f));

            CreateItem(basePath + "Lumas/", "luma_ninja", "Shadow Luma", 
                "Gölgelerin efendisi.", 
                ShopCategory.LumaSkin, ItemRarity.Epic, 
                CurrencyType.NebulaShard, 75, false, new Color(0.2f, 0.2f, 0.2f));

            CreateItem(basePath + "Lumas/", "luma_angel", "Angel Luma", 
                "Gökyüzünden inen koruyucu melek.", 
                ShopCategory.LumaSkin, ItemRarity.Legendary, 
                CurrencyType.NebulaShard, 150, false, Color.white);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ShopItemCreator] ✅ Varsayılan itemler oluşturuldu!");
        }

        private static void CreateFolderStructure()
        {
            // Ana klasörler
            EnsureFolder("Assets/_Game");
            EnsureFolder("Assets/_Game/Data");
            EnsureFolder("Assets/_Game/Data/Shop");
            EnsureFolder("Assets/_Game/Data/Shop/Items");
            EnsureFolder("Assets/_Game/Data/Shop/Items/SparkCores");
            EnsureFolder("Assets/_Game/Data/Shop/Items/Trails");
            EnsureFolder("Assets/_Game/Data/Shop/Items/Lumas");
            EnsureFolder("Assets/_Game/Data/Shop/Items/DeathEffects");

            AssetDatabase.Refresh();
            Debug.Log("[ShopItemCreator] Klasör yapısı oluşturuldu");
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path).Replace("\\", "/");
                string folderName = Path.GetFileName(path);
                
                if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
                {
                    AssetDatabase.CreateFolder(parent, folderName);
                }
            }
        }

        private static void CreateItem(string path, string id, string displayName, 
            string description, ShopCategory category, ItemRarity rarity,
            CurrencyType currency, int price, bool defaultOwned, Color color)
        {
            // Klasörün var olduğundan emin ol
            string folderPath = path.TrimEnd('/');
            EnsureFolder(folderPath);

            string assetPath = path + id + ".asset";

            // Zaten varsa atla
            if (AssetDatabase.LoadAssetAtPath<ShopItemData>(assetPath) != null)
            {
                Debug.Log($"[ShopItemCreator] Zaten var: {displayName}");
                return;
            }

            // Asset oluştur
            ShopItemData item = ScriptableObject.CreateInstance<ShopItemData>();
            item.itemId = id;
            item.displayName = displayName;
            item.description = description;
            item.category = category;
            item.rarity = rarity;
            item.currencyType = currency;
            item.price = price;
            item.isDefaultOwned = defaultOwned;
            item.primaryColor = color;

            AssetDatabase.CreateAsset(item, assetPath);
            Debug.Log($"[ShopItemCreator] ✅ Oluşturuldu: {displayName}");
        }

        [MenuItem("SparkShot/Shop/2. Create Shop Database")]
        public static void CreateShopDatabase()
        {
            EnsureFolder("Assets/_Game/Data");
            EnsureFolder("Assets/_Game/Data/Shop");

            string path = "Assets/_Game/Data/Shop/ShopDatabase.asset";

            // Zaten varsa yükle
            ShopDatabase db = AssetDatabase.LoadAssetAtPath<ShopDatabase>(path);
            
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ShopDatabase>();
                AssetDatabase.CreateAsset(db, path);
            }

            // Temizle ve yeniden doldur
            db.allItems.Clear();

            // Tüm itemleri bul
            string[] guids = AssetDatabase.FindAssets("t:ShopItemData");
            foreach (string guid in guids)
            {
                string itemPath = AssetDatabase.GUIDToAssetPath(guid);
                ShopItemData item = AssetDatabase.LoadAssetAtPath<ShopItemData>(itemPath);
                if (item != null && !db.allItems.Contains(item))
                {
                    db.allItems.Add(item);
                }
            }

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ShopItemCreator] ✅ ShopDatabase güncellendi! ({db.allItems.Count} item)");
        }

        [MenuItem("SparkShot/Shop/3. Setup Managers in Scene")]
        public static void SetupManagersInScene()
        {
            // CurrencyManager
            if (Object.FindFirstObjectByType<CurrencyManager>() == null)
            {
                GameObject go = new GameObject("[CurrencyManager]");
                go.AddComponent<CurrencyManager>();
                Debug.Log("[Setup] ✅ CurrencyManager oluşturuldu");
            }

            // ShopManager
            var shopManager = Object.FindFirstObjectByType<ShopManager>();
            if (shopManager == null)
            {
                GameObject go = new GameObject("[ShopManager]");
                shopManager = go.AddComponent<ShopManager>();
                Debug.Log("[Setup] ✅ ShopManager oluşturuldu");
            }

            // Database'i bağla
            ShopDatabase db = AssetDatabase.LoadAssetAtPath<ShopDatabase>("Assets/_Game/Data/Shop/ShopDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(shopManager);
                var prop = so.FindProperty("_database");
                if (prop != null)
                {
                    prop.objectReferenceValue = db;
                    so.ApplyModifiedProperties();
                    Debug.Log("[Setup] ✅ Database bağlandı");
                }
            }

            // SkinSystem
            if (Object.FindFirstObjectByType<SkinSystem>() == null)
            {
                GameObject go = new GameObject("[SkinSystem]");
                go.AddComponent<SkinSystem>();
                Debug.Log("[Setup] ✅ SkinSystem oluşturuldu");
            }

            Debug.Log("[Setup] ✅ Tüm manager'lar hazır!");
        }
    }
}
#endif