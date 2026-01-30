// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/UI/ShopUIController.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using SparkShot.Core;
using SparkShot.Systems.Shop;

namespace SparkShot.UI
{
    /// <summary>
    /// Shop UI yönetim sistemi.
    /// Mağaza paneli, item kartları, satın alma UI
    /// </summary>
    public class ShopUIController : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR - PANELS
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("PANELLER")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private GameObject _shopPanel;
        [SerializeField] private GameObject _itemDetailPanel;
        [SerializeField] private GameObject _purchaseConfirmPanel;

        [Header("══════════════════════════════════════")]
        [Header("CURRENCY DISPLAY")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private TextMeshProUGUI _starDustText;
        [SerializeField] private TextMeshProUGUI _nebulaShardText;

        [Header("══════════════════════════════════════")]
        [Header("KATEGORİ BUTONLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private Button _sparkCoreTab;
        [SerializeField] private Button _trailTab;
        [SerializeField] private Button _lumaTab;
        [SerializeField] private Button _deathEffectTab;

        [Header("══════════════════════════════════════")]
        [Header("ITEM GRID")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private Transform _itemGridParent;
        [SerializeField] private GameObject _itemCardPrefab;

        [Header("══════════════════════════════════════")]
        [Header("ITEM DETAIL")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private Image _detailIcon;
        [SerializeField] private TextMeshProUGUI _detailName;
        [SerializeField] private TextMeshProUGUI _detailDescription;
        [SerializeField] private TextMeshProUGUI _detailRarity;
        [SerializeField] private TextMeshProUGUI _detailPrice;
        [SerializeField] private Image _detailPriceIcon;
        [SerializeField] private Button _buyButton;
        [SerializeField] private Button _equipButton;
        [SerializeField] private TextMeshProUGUI _ownedLabel;

        [Header("══════════════════════════════════════")]
        [Header("PREFAB REFERANSLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private Sprite _starDustIcon;
        [SerializeField] private Sprite _nebulaShardIcon;
        [SerializeField] private Sprite _gemsIcon;

        [Header("══════════════════════════════════════")]
        [Header("DEBUG")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private bool _showDebugLogs = true;

        // ═══════════════════════════════════════════════════════════════════
        // PRIVATE
        // ═══════════════════════════════════════════════════════════════════

        private ShopCategory _currentCategory = ShopCategory.SparkCore;
        private ShopItemData _selectedItem;
        private List<GameObject> _spawnedCards = new List<GameObject>();

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Start()
        {
            SetupButtons();
            SubscribeToEvents();
            UpdateCurrencyDisplay();

            // Başlangıçta kapat
            CloseShop();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        // ═══════════════════════════════════════════════════════════════════
        // SETUP
        // ═══════════════════════════════════════════════════════════════════

        private void SetupButtons()
        {
            // Kategori tabları
            if (_sparkCoreTab != null)
                _sparkCoreTab.onClick.AddListener(() => SelectCategory(ShopCategory.SparkCore));
            if (_trailTab != null)
                _trailTab.onClick.AddListener(() => SelectCategory(ShopCategory.Trail));
            if (_lumaTab != null)
                _lumaTab.onClick.AddListener(() => SelectCategory(ShopCategory.LumaSkin));
            if (_deathEffectTab != null)
                _deathEffectTab.onClick.AddListener(() => SelectCategory(ShopCategory.DeathEffect));

            // Detail panel butonları
            if (_buyButton != null)
                _buyButton.onClick.AddListener(OnBuyClicked);
            if (_equipButton != null)
                _equipButton.onClick.AddListener(OnEquipClicked);
        }

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Subscribe<ItemPurchasedEvent>(OnItemPurchased);
            EventBus.Subscribe<ItemEquippedEvent>(OnItemEquipped);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<CurrencyChangedEvent>(OnCurrencyChanged);
            EventBus.Unsubscribe<ItemPurchasedEvent>(OnItemPurchased);
            EventBus.Unsubscribe<ItemEquippedEvent>(OnItemEquipped);
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Mağazayı aç
        /// </summary>
        public void OpenShop()
        {
            if (_shopPanel != null)
                _shopPanel.SetActive(true);

            UpdateCurrencyDisplay();
            SelectCategory(_currentCategory);
            CloseItemDetail();

            if (_showDebugLogs)
                Debug.Log("[ShopUI] Mağaza açıldı");
        }

        /// <summary>
        /// Mağazayı kapat
        /// </summary>
        public void CloseShop()
        {
            if (_shopPanel != null)
                _shopPanel.SetActive(false);

            CloseItemDetail();
            ClosePurchaseConfirm();

            if (_showDebugLogs)
                Debug.Log("[ShopUI] Mağaza kapatıldı");
        }

        /// <summary>
        /// Mağaza açık mı?
        /// </summary>
        public bool IsOpen => _shopPanel != null && _shopPanel.activeSelf;

        // ═══════════════════════════════════════════════════════════════════
        // CATEGORY SELECTION
        // ═══════════════════════════════════════════════════════════════════

        private void SelectCategory(ShopCategory category)
        {
            _currentCategory = category;
            RefreshItemGrid();
            UpdateTabHighlights();
            CloseItemDetail();

            if (_showDebugLogs)
                Debug.Log($"[ShopUI] Kategori seçildi: {category}");
        }

        private void UpdateTabHighlights()
        {
            // Tab highlight renkleri (seçili = parlak, değil = soluk)
            Color selected = Color.white;
            Color unselected = new Color(0.5f, 0.5f, 0.5f);

            if (_sparkCoreTab != null)
                _sparkCoreTab.GetComponent<Image>().color = _currentCategory == ShopCategory.SparkCore ? selected : unselected;
            if (_trailTab != null)
                _trailTab.GetComponent<Image>().color = _currentCategory == ShopCategory.Trail ? selected : unselected;
            if (_lumaTab != null)
                _lumaTab.GetComponent<Image>().color = _currentCategory == ShopCategory.LumaSkin ? selected : unselected;
            if (_deathEffectTab != null)
                _deathEffectTab.GetComponent<Image>().color = _currentCategory == ShopCategory.DeathEffect ? selected : unselected;
        }

        // ═══════════════════════════════════════════════════════════════════
        // ITEM GRID
        // ═══════════════════════════════════════════════════════════════════

        private void RefreshItemGrid()
        {
            // Eski kartları temizle
            foreach (var card in _spawnedCards)
            {
                if (card != null) Destroy(card);
            }
            _spawnedCards.Clear();

            // Database'den itemleri al
            if (!ShopManager.HasInstance || ShopManager.Instance.Database == null)
            {
                if (_showDebugLogs)
                    Debug.LogWarning("[ShopUI] ShopManager veya Database bulunamadı!");
                return;
            }

            var items = ShopManager.Instance.Database.GetItemsByCategory(_currentCategory);

            // Kartları oluştur
            foreach (var item in items)
            {
                CreateItemCard(item);
            }
        }

        private void CreateItemCard(ShopItemData item)
        {
            if (_itemCardPrefab == null || _itemGridParent == null) return;

            GameObject card = Instantiate(_itemCardPrefab, _itemGridParent);
            _spawnedCards.Add(card);

            // Kart bileşenlerini bul ve ayarla
            var icon = card.transform.Find("Icon")?.GetComponent<Image>();
            var nameText = card.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            var priceText = card.transform.Find("Price")?.GetComponent<TextMeshProUGUI>();
            var rarityBorder = card.transform.Find("RarityBorder")?.GetComponent<Image>();
            var ownedCheck = card.transform.Find("OwnedCheck")?.gameObject;
            var equippedBadge = card.transform.Find("EquippedBadge")?.gameObject;
            var lockedOverlay = card.transform.Find("LockedOverlay")?.gameObject;
            var button = card.GetComponent<Button>();

            // Değerleri ata
            if (icon != null && item.icon != null)
                icon.sprite = item.icon;

            if (icon != null)
                icon.color = item.primaryColor;

            if (nameText != null)
                nameText.text = item.displayName;

            if (priceText != null)
            {
                bool isOwned = ShopManager.Instance.IsOwned(item.itemId);
                priceText.text = isOwned ? "OWNED" : $"{item.price}";
                priceText.color = isOwned ? Color.green : Color.white;
            }

            if (rarityBorder != null)
                rarityBorder.color = item.GetRarityColor();

            if (ownedCheck != null)
                ownedCheck.SetActive(ShopManager.Instance.IsOwned(item.itemId));

            if (equippedBadge != null)
                equippedBadge.SetActive(ShopManager.Instance.IsEquipped(item.itemId));

            if (lockedOverlay != null)
                lockedOverlay.SetActive(item.isLocked);

            // Tıklama eventi
            if (button != null)
            {
                ShopItemData capturedItem = item; // Closure için
                button.onClick.AddListener(() => SelectItem(capturedItem));
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // ITEM DETAIL
        // ═══════════════════════════════════════════════════════════════════

        private void SelectItem(ShopItemData item)
        {
            _selectedItem = item;
            ShowItemDetail(item);

            if (_showDebugLogs)
                Debug.Log($"[ShopUI] Item seçildi: {item.displayName}");
        }

        private void ShowItemDetail(ShopItemData item)
        {
            if (_itemDetailPanel == null) return;

            _itemDetailPanel.SetActive(true);

            // Bilgileri doldur
            if (_detailIcon != null && item.icon != null)
            {
                _detailIcon.sprite = item.icon;
                _detailIcon.color = item.primaryColor;
            }

            if (_detailName != null)
                _detailName.text = item.displayName;

            if (_detailDescription != null)
                _detailDescription.text = item.description;

            if (_detailRarity != null)
            {
                _detailRarity.text = item.GetRarityName();
                _detailRarity.color = item.GetRarityColor();
            }

            if (_detailPrice != null)
                _detailPrice.text = item.price.ToString();

            if (_detailPriceIcon != null)
            {
                _detailPriceIcon.sprite = item.currencyType switch
                {
                    CurrencyType.StarDust => _starDustIcon,
                    CurrencyType.NebulaShard => _nebulaShardIcon,
                    CurrencyType.Gems => _gemsIcon,
                    _ => _starDustIcon
                };
            }

            // Buton durumları
            bool isOwned = ShopManager.Instance.IsOwned(item.itemId);
            bool isEquipped = ShopManager.Instance.IsEquipped(item.itemId);
            bool canBuy = ShopManager.Instance.CanPurchase(item);

            if (_buyButton != null)
            {
                _buyButton.gameObject.SetActive(!isOwned);
                _buyButton.interactable = canBuy;
            }

            if (_equipButton != null)
            {
                _equipButton.gameObject.SetActive(isOwned && !isEquipped);
            }

            if (_ownedLabel != null)
            {
                if (isEquipped)
                    _ownedLabel.text = "EQUIPPED";
                else if (isOwned)
                    _ownedLabel.text = "OWNED";
                else
                    _ownedLabel.text = "";
            }
        }

        private void CloseItemDetail()
        {
            if (_itemDetailPanel != null)
                _itemDetailPanel.SetActive(false);

            _selectedItem = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PURCHASE
        // ═══════════════════════════════════════════════════════════════════

        private void OnBuyClicked()
        {
            if (_selectedItem == null) return;

            // Satın al
            if (ShopManager.Instance.PurchaseItem(_selectedItem))
            {
                // Başarılı - UI güncelle
                RefreshItemGrid();
                ShowItemDetail(_selectedItem);
            }
        }

        private void OnEquipClicked()
        {
            if (_selectedItem == null) return;

            if (ShopManager.Instance.EquipItem(_selectedItem))
            {
                RefreshItemGrid();
                ShowItemDetail(_selectedItem);
            }
        }

        private void ClosePurchaseConfirm()
        {
            if (_purchaseConfirmPanel != null)
                _purchaseConfirmPanel.SetActive(false);
        }

        // ═══════════════════════════════════════════════════════════════════
        // CURRENCY DISPLAY
        // ═══════════════════════════════════════════════════════════════════

        private void UpdateCurrencyDisplay()
        {
            if (!CurrencyManager.HasInstance) return;

            if (_starDustText != null)
                _starDustText.text = CurrencyManager.Instance.StarDust.ToString("N0");

            if (_nebulaShardText != null)
                _nebulaShardText.text = CurrencyManager.Instance.NebulaShard.ToString("N0");
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        // ═══════════════════════════════════════════════════════════════════

        private void OnCurrencyChanged(CurrencyChangedEvent e)
        {
            UpdateCurrencyDisplay();
        }

        private void OnItemPurchased(ItemPurchasedEvent e)
        {
            RefreshItemGrid();

            if (_selectedItem != null && _selectedItem.itemId == e.Item.itemId)
            {
                ShowItemDetail(_selectedItem);
            }
        }

        private void OnItemEquipped(ItemEquippedEvent e)
        {
            RefreshItemGrid();

            if (_selectedItem != null)
            {
                ShowItemDetail(_selectedItem);
            }
        }
    }
}