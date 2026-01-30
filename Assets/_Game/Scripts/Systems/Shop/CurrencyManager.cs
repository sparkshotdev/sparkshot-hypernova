// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/Shop/CurrencyManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System;
using SparkShot.Core;

namespace SparkShot.Systems.Shop
{
    // ═══════════════════════════════════════════════════════════════════════
    // ENUMS
    // ═══════════════════════════════════════════════════════════════════════

    public enum CurrencyType
    {
        StarDust = 0,       // Ana para (oyun içi kazanılır)
        NebulaShard = 1,    // Premium para (IAP veya özel görevler)
        Gems = 2            // Event parası
    }

    // ═══════════════════════════════════════════════════════════════════════
    // EVENTS
    // ═══════════════════════════════════════════════════════════════════════

    public class CurrencyChangedEvent : GameEvent
    {
        public CurrencyType Type { get; set; }
        public int OldAmount { get; set; }
        public int NewAmount { get; set; }
        public int Delta { get; set; }
    }

    public class CurrencyNotEnoughEvent : GameEvent
    {
        public CurrencyType Type { get; set; }
        public int Required { get; set; }
        public int Current { get; set; }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // CURRENCY MANAGER
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Para birimi yönetim sistemi.
    /// StarDust, NebulaShard, Gems
    /// </summary>
    public class CurrencyManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        private static CurrencyManager _instance;
        public static CurrencyManager Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR
        // ═══════════════════════════════════════════════════════════════════

        [Header("══════════════════════════════════════")]
        [Header("BAŞLANGIÇ DEĞERLERİ")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private int _startingStarDust = 500;
        [SerializeField] private int _startingNebulaShard = 0;
        [SerializeField] private int _startingGems = 0;

        [Header("══════════════════════════════════════")]
        [Header("KAZANÇ AYARLARI")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private int _starDustPerMeter = 1;
        [SerializeField] private int _starDustPerOrbit = 5;
        [SerializeField] private int _starDustPerRicochet = 10;
        [SerializeField] private int _starDustPerPerfect = 25;
        [SerializeField] private float _comboMultiplierMax = 2f;

        [Header("══════════════════════════════════════")]
        [Header("DEBUG")]
        [Header("══════════════════════════════════════")]

        [SerializeField] private bool _showDebugLogs = true;
        [SerializeField] private bool _resetOnStart = false;

        // ═══════════════════════════════════════════════════════════════════
        // PRIVATE
        // ═══════════════════════════════════════════════════════════════════

        private int _starDust;
        private int _nebulaShard;
        private int _gems;

        // Run sırasında kazanılan (henüz eklenmemiş)
        private int _pendingStarDust;
        private int _currentCombo;

        // PlayerPrefs keys
        private const string KEY_STARDUST = "Currency_StarDust";
        private const string KEY_NEBULASHARD = "Currency_NebulaShard";
        private const string KEY_GEMS = "Currency_Gems";
        private const string KEY_FIRST_RUN = "Currency_FirstRun";

        // ═══════════════════════════════════════════════════════════════════
        // PROPERTIES
        // ═══════════════════════════════════════════════════════════════════

        public int StarDust => _starDust;
        public int NebulaShard => _nebulaShard;
        public int Gems => _gems;
        public int PendingStarDust => _pendingStarDust;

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

            LoadCurrency();
        }

        private void Start()
        {
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_instance == this) _instance = null;
        }

        // ═══════════════════════════════════════════════════════════════════
        // LOAD / SAVE
        // ═══════════════════════════════════════════════════════════════════

        private void LoadCurrency()
        {
            if (_resetOnStart)
            {
                PlayerPrefs.DeleteKey(KEY_FIRST_RUN);
            }

            // İlk çalışma kontrolü
            bool isFirstRun = !PlayerPrefs.HasKey(KEY_FIRST_RUN);

            if (isFirstRun)
            {
                _starDust = _startingStarDust;
                _nebulaShard = _startingNebulaShard;
                _gems = _startingGems;

                PlayerPrefs.SetInt(KEY_FIRST_RUN, 1);
                SaveCurrency();

                if (_showDebugLogs)
                    Debug.Log($"[Currency] 🎁 İlk açılış! Başlangıç: {_starDust} StarDust");
            }
            else
            {
                _starDust = PlayerPrefs.GetInt(KEY_STARDUST, _startingStarDust);
                _nebulaShard = PlayerPrefs.GetInt(KEY_NEBULASHARD, 0);
                _gems = PlayerPrefs.GetInt(KEY_GEMS, 0);

                if (_showDebugLogs)
                    Debug.Log($"[Currency] ✅ Yüklendi: {_starDust} SD, {_nebulaShard} NS, {_gems} G");
            }
        }

        private void SaveCurrency()
        {
            PlayerPrefs.SetInt(KEY_STARDUST, _starDust);
            PlayerPrefs.SetInt(KEY_NEBULASHARD, _nebulaShard);
            PlayerPrefs.SetInt(KEY_GEMS, _gems);
            PlayerPrefs.Save();
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - GET
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Belirtilen para biriminin miktarını döner
        /// </summary>
        public int GetCurrency(CurrencyType type)
        {
            return type switch
            {
                CurrencyType.StarDust => _starDust,
                CurrencyType.NebulaShard => _nebulaShard,
                CurrencyType.Gems => _gems,
                _ => 0
            };
        }

        /// <summary>
        /// Yeterli para var mı?
        /// </summary>
        public bool HasEnough(CurrencyType type, int amount)
        {
            return GetCurrency(type) >= amount;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - ADD
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Para ekle
        /// </summary>
        public void AddCurrency(CurrencyType type, int amount)
        {
            if (amount <= 0) return;

            int oldAmount = GetCurrency(type);

            switch (type)
            {
                case CurrencyType.StarDust:
                    _starDust += amount;
                    break;
                case CurrencyType.NebulaShard:
                    _nebulaShard += amount;
                    break;
                case CurrencyType.Gems:
                    _gems += amount;
                    break;
            }

            SaveCurrency();

            // Event yayınla
            EventBus.Publish(new CurrencyChangedEvent
            {
                Type = type,
                OldAmount = oldAmount,
                NewAmount = GetCurrency(type),
                Delta = amount
            });

            if (_showDebugLogs)
                Debug.Log($"[Currency] +{amount} {type} (Toplam: {GetCurrency(type)})");
        }

        /// <summary>
        /// Pending (bekleyen) StarDust ekle (run sırasında)
        /// </summary>
        public void AddPendingStarDust(int amount)
        {
            if (amount <= 0) return;

            float comboMult = 1f + (_currentCombo * 0.1f);
            comboMult = Mathf.Min(comboMult, _comboMultiplierMax);

            int finalAmount = Mathf.RoundToInt(amount * comboMult);
            _pendingStarDust += finalAmount;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API - SPEND
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Para harca (başarılı olursa true döner)
        /// </summary>
        public bool SpendCurrency(CurrencyType type, int amount)
        {
            if (amount <= 0) return true;

            int current = GetCurrency(type);

            if (current < amount)
            {
                // Yeterli para yok
                EventBus.Publish(new CurrencyNotEnoughEvent
                {
                    Type = type,
                    Required = amount,
                    Current = current
                });

                if (_showDebugLogs)
                    Debug.LogWarning($"[Currency] ❌ Yetersiz {type}! Gerekli: {amount}, Mevcut: {current}");

                return false;
            }

            int oldAmount = current;

            switch (type)
            {
                case CurrencyType.StarDust:
                    _starDust -= amount;
                    break;
                case CurrencyType.NebulaShard:
                    _nebulaShard -= amount;
                    break;
                case CurrencyType.Gems:
                    _gems -= amount;
                    break;
            }

            SaveCurrency();

            // Event yayınla
            EventBus.Publish(new CurrencyChangedEvent
            {
                Type = type,
                OldAmount = oldAmount,
                NewAmount = GetCurrency(type),
                Delta = -amount
            });

            if (_showDebugLogs)
                Debug.Log($"[Currency] -{amount} {type} (Kalan: {GetCurrency(type)})");

            return true;
        }

        // ═══════════════════════════════════════════════════════════════════
        // RUN SONU İŞLEMLERİ
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Run bittiğinde pending StarDust'ı ekle
        /// </summary>
        public int ClaimPendingStarDust()
        {
            int claimed = _pendingStarDust;

            if (claimed > 0)
            {
                AddCurrency(CurrencyType.StarDust, claimed);
                _pendingStarDust = 0;
            }

            return claimed;
        }

        /// <summary>
        /// Run için kazanç hesapla
        /// </summary>
        public int CalculateRunReward(float height, int score, int maxCombo)
        {
            int reward = 0;

            // Yükseklik bonusu (her 10m için 1 StarDust)
            reward += Mathf.FloorToInt(height / 10f) * _starDustPerMeter;

            // Skor bonusu (her 100 puan için 1 StarDust)
            reward += score / 100;

            // Combo bonusu
            reward += maxCombo * 2;

            // Minimum ödül
            reward = Mathf.Max(reward, 10);

            return reward;
        }

        /// <summary>
        /// Pending'i sıfırla (run başında)
        /// </summary>
        public void ResetPending()
        {
            _pendingStarDust = 0;
            _currentCombo = 0;
        }

        // ═══════════════════════════════════════════════════════════════════
        // EVENTS
        // ═══════════════════════════════════════════════════════════════════

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfect);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfect);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            AddPendingStarDust(_starDustPerOrbit);
        }

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            _currentCombo = e.ComboCount;
            AddPendingStarDust(_starDustPerRicochet);
        }

        private void OnPerfect(PerfectLaunchEvent e)
        {
            AddPendingStarDust(_starDustPerPerfect);
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            // Run sonunda pending'i claim et
            int claimed = ClaimPendingStarDust();

            if (_showDebugLogs)
                Debug.Log($"[Currency] 💰 Run sonu: +{claimed} StarDust kazanıldı!");
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing && e.PreviousState != GameState.Paused)
            {
                ResetPending();
            }
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            switch (e.Type)
            {
                case LootType.StarDust:
                    AddPendingStarDust(e.Amount);
                    break;
                case LootType.NebulaShard:
                    AddCurrency(CurrencyType.NebulaShard, e.Amount);
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // DEBUG
        // ═══════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
        [ContextMenu("Add 1000 StarDust")]
        private void DebugAdd1000StarDust()
        {
            AddCurrency(CurrencyType.StarDust, 1000);
        }

        [ContextMenu("Add 100 NebulaShard")]
        private void DebugAdd100NebulaShard()
        {
            AddCurrency(CurrencyType.NebulaShard, 100);
        }

        [ContextMenu("Reset All Currency")]
        private void DebugResetCurrency()
        {
            PlayerPrefs.DeleteKey(KEY_STARDUST);
            PlayerPrefs.DeleteKey(KEY_NEBULASHARD);
            PlayerPrefs.DeleteKey(KEY_GEMS);
            PlayerPrefs.DeleteKey(KEY_FIRST_RUN);
            PlayerPrefs.Save();
            LoadCurrency();
        }
#endif
    }
}