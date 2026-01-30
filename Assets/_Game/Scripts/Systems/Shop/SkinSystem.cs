// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Shop/SkinSystem.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems.Shop
{
    /// <summary>
    /// Skin uygulama sistemi.
    /// Spark, Trail, Luma skinlerini oyuna uygular.
    /// </summary>
    public class SkinSystem : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        private static SkinSystem _instance;
        public static SkinSystem Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("REFERANSLAR")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private SparkController _spark;
        [SerializeField] private LumaController _luma;
        [SerializeField] private TrailRenderer _sparkTrail;

        [Header("══════════════════════════════════════")]
        [Header("DEBUG")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private bool _showDebugLogs = true;

        // ═══════════════════════════════════════════════════════════════════
        // PRIVATE
        // ═══════════════════════════════════════════════════════════════════

        private SpriteRenderer _sparkSprite;
        private SpriteRenderer _lumaSprite;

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
        }

        private void Start()
        {
            FindReferences();
            SubscribeToEvents();
            ApplyAllEquippedSkins();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_instance == this) _instance = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // INITIALIZATION
        // ═══════════════════════════════════════════════════════════════════

        private void FindReferences()
        {
            if (_spark == null)
                _spark = FindFirstObjectByType<SparkController>();

            if (_luma == null)
                _luma = FindFirstObjectByType<LumaController>();

            if (_spark != null)
            {
                _sparkSprite = _spark.GetComponentInChildren<SpriteRenderer>();
                _sparkTrail = _spark.GetComponentInChildren<TrailRenderer>();
            }

            if (_luma != null)
            {
                _lumaSprite = _luma.GetComponentInChildren<SpriteRenderer>();
            }
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<ItemEquippedEvent>(OnItemEquipped);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<ItemEquippedEvent>(OnItemEquipped);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        // ═══════════════════════════════════════════════════════════════════

        private void OnItemEquipped(ItemEquippedEvent e)
        {
            ApplySkin(e.Item);
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing)
            {
                FindReferences();
                ApplyAllEquippedSkins();
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // APPLY SKINS
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Tüm equipped skinleri uygula
        /// </summary>
        public void ApplyAllEquippedSkins()
        {
            if (!ShopManager.HasInstance) return;

            // Spark Core
            var sparkCore = ShopManager.Instance.GetEquippedItem(ShopCategory.SparkCore);
            if (sparkCore != null) ApplySparkCore(sparkCore);

            // Trail
            var trail = ShopManager.Instance.GetEquippedItem(ShopCategory.Trail);
            if (trail != null) ApplyTrail(trail);

            // Luma
            var lumaSkin = ShopManager.Instance.GetEquippedItem(ShopCategory.LumaSkin);
            if (lumaSkin != null) ApplyLumaSkin(lumaSkin);

            if (_showDebugLogs)
                Debug.Log("[SkinSystem] ✅ Tüm skinler uygulandı");
        }

        /// <summary>
        /// Tek bir skin uygula
        /// </summary>
        public void ApplySkin(ShopItemData item)
        {
            if (item == null) return;

            switch (item.category)
            {
                case ShopCategory.SparkCore:
                    ApplySparkCore(item);
                    break;
                case ShopCategory.Trail:
                    ApplyTrail(item);
                    break;
                case ShopCategory.LumaSkin:
                    ApplyLumaSkin(item);
                    break;
                case ShopCategory.DeathEffect:
                    // Death effect için özel işlem gerekmez, 
                    // ölüm anında GetEquippedItem ile alınır
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // SPARK CORE
        // ═══════════════════════════════════════════════════════════════════

        private void ApplySparkCore(ShopItemData item)
        {
            if (_sparkSprite == null)
            {
                FindReferences();
                if (_sparkSprite == null) return;
            }

            // Renk uygula
            _sparkSprite.color = item.primaryColor;

            // Sprite uygula (varsa)
            if (item.icon != null)
            {
                _sparkSprite.sprite = item.icon;
            }

            if (_showDebugLogs)
                Debug.Log($"[SkinSystem] Spark Core uygulandı: {item.displayName}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // TRAIL
        // ═══════════════════════════════════════════════════════════════════

        private void ApplyTrail(ShopItemData item)
        {
            if (_sparkTrail == null)
            {
                FindReferences();
                if (_sparkTrail == null) return;
            }

            // Gradient uygula
            if (item.trailGradient != null && item.trailGradient.colorKeys.Length > 0)
            {
                _sparkTrail.colorGradient = item.trailGradient;
            }
            else
            {
                // Varsayılan gradient (primary → şeffaf)
                Gradient grad = new Gradient();
                grad.SetKeys(
                    new GradientColorKey[] 
                    { 
                        new GradientColorKey(item.primaryColor, 0f), 
                        new GradientColorKey(item.secondaryColor, 1f) 
                    },
                    new GradientAlphaKey[] 
                    { 
                        new GradientAlphaKey(1f, 0f), 
                        new GradientAlphaKey(0f, 1f) 
                    }
                );
                _sparkTrail.colorGradient = grad;
            }

            // Trail ayarları
            if (item.trailWidth > 0)
            {
                _sparkTrail.startWidth = item.trailWidth;
                _sparkTrail.endWidth = item.trailWidth * 0.1f;
            }

            if (item.trailTime > 0)
            {
                _sparkTrail.time = item.trailTime;
            }

            if (_showDebugLogs)
                Debug.Log($"[SkinSystem] Trail uygulandı: {item.displayName}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // LUMA SKIN
        // ═══════════════════════════════════════════════════════════════════

        private void ApplyLumaSkin(ShopItemData item)
        {
            if (_lumaSprite == null)
            {
                FindReferences();
                if (_lumaSprite == null) return;
            }

            // Renk uygula
            _lumaSprite.color = item.primaryColor;

            // Sprite uygula (varsa)
            if (item.icon != null)
            {
                _lumaSprite.sprite = item.icon;
            }

            if (_showDebugLogs)
                Debug.Log($"[SkinSystem] Luma Skin uygulandı: {item.displayName}");
        }

        // ═══════════════════════════════════════════════════════════════════
        // DEATH EFFECT
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Ölüm efektini spawn et (dışarıdan çağrılır)
        /// </summary>
        public void SpawnDeathEffect(Vector3 position)
        {
            if (!ShopManager.HasInstance) return;

            var deathItem = ShopManager.Instance.GetEquippedItem(ShopCategory.DeathEffect);
            if (deathItem == null || deathItem.deathEffectPrefab == null) return;

            GameObject effect = Instantiate(deathItem.deathEffectPrefab, position, Quaternion.identity);
            
            // Otomatik yok et
            Destroy(effect, 3f);

            if (_showDebugLogs)
                Debug.Log($"[SkinSystem] Death Effect spawn: {deathItem.displayName}");
        }
    }
}