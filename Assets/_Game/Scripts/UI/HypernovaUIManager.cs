// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/UI/HypernovaUIManager.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 5.0 (HATASIZ FİNAL - AAA Kalite)
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using SparkShot.Core;

// Opsiyonel namespace'ler - varsa kullan
#if SPARKSHOT_DIFFICULTY
using SparkShot.Systems.Difficulty;
#endif

namespace SparkShot.UI
{
    /// <summary>
    /// HYPERNOVA UI MANAGER - TAM ÇALIŞAN FİNAL VERSİYON
    /// </summary>
    public class HypernovaUIManager : MonoBehaviour
    {
        #region === SINGLETON ===
        
        private static HypernovaUIManager _instance;
        public static HypernovaUIManager Instance => _instance;
        public static bool HasInstance => _instance != null;
        
        #endregion

        #region === AYARLAR ===

        [Header("=== ANİMASYON ===")]
        [SerializeField] private float _panelFadeDuration = 0.3f;
        [SerializeField] private bool _useScaleAnimation = true;
        [SerializeField] private AnimationCurve _animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("=== JUDGMENT ===")]
        [SerializeField] private float _judgmentDuration = 0.6f;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showDebugLogs = true;

        #endregion

        #region === PANEL REFERANSLARI ===

        private CanvasGroup _mainMenuPanel;
        private CanvasGroup _gameUIPanel;
        private CanvasGroup _pausePanel;
        private CanvasGroup _gameOverPanel;
        private CanvasGroup _settingsPanel;
        private CanvasGroup _difficultyPanel;
        private CanvasGroup _sparksRoomPanel;
        private CanvasGroup _odysseyPanel;
        private CanvasGroup _nexusPanel;
        private CanvasGroup _shopPanel;
        private CanvasGroup _deathMessagePanel;
        private CanvasGroup _rewardPopup;

        #endregion

        #region === BUTON REFERANSLARI ===

        private Button _playButton;
        private Button _odysseyButton;
        private Button _sparksRoomButton;
        private Button _nexusButton;
        private Button _shopButton;
        private Button _settingsButton;
        private Button _quitButton;
        private Button _pauseButton;
        private Button _resumeButton;
        private Button _restartButton;
        private Button _pauseSettingsButton;
        private Button _mainMenuButton;
        private Button _retryButton;
        private Button _gameOverMenuButton;
        private Button _settingsBackButton;
        private Button _easyButton;
        private Button _normalButton;
        private Button _hardButton;
        private Button _difficultyBackButton;
        private Button _sparksRoomBackButton;
        private Button _odysseyBackButton;
        private Button _nexusBackButton;
        private Button _shopBackButton;
        private Button _closeRewardButton;

        #endregion

        #region === TEXT REFERANSLARI ===

        private TMP_Text _starDustText;
        private TMP_Text _nexusTokenText;
        private TMP_Text _scoreValueText;
        private TMP_Text _heightValueText;
        private TMP_Text _starDustHUDText;
        private TMP_Text _comboText;
        private TMP_Text _centerMessageText;
        private TMP_Text _judgmentText;
        private TMP_Text _finalScoreText;
        private TMP_Text _finalHeightText;
        private TMP_Text _bestScoreText;
        private TMP_Text _starDustEarnedText;
        private TMP_Text _maxComboText;
        private TMP_Text _deathReasonText;
        private TMP_Text _deathMainText;
        private TMP_Text _deathSubText;
        private TMP_Text _nexusTokenDisplayText;
        private TMP_Text _shopStarDustText;
        private TMP_Text _odysseyStarsText;

        private Slider _voidProximitySlider;
        private Slider _musicVolumeSlider;
        private Slider _sfxVolumeSlider;
        private Slider _screenShakeSlider;

        private GameObject _voidWarningOverlay;
        private GameObject _newRecordBadge;

        #endregion

        #region === PRIVATE STATE ===

        private CanvasGroup _currentPanel;
        private Stack<CanvasGroup> _panelHistory = new Stack<CanvasGroup>();
        private Coroutine _transitionCoroutine;
        private Coroutine _judgmentCoroutine;
        private Coroutine _comboFadeCoroutine;
        private bool _isTransitioning;

        private int _displayedScore;
        private int _targetScore;
        private int _displayedHeight;
        private int _targetHeight;
        private int _displayedStarDust;
        private int _targetStarDust;
        private int _currentCombo;
        private int _maxCombo;
        private int _sessionStarDustEarned;
        private string _lastDeathReason = "Void";

        private readonly Color COLOR_PERFECT = new Color(1f, 0.84f, 0f);
        private readonly Color COLOR_GREAT = new Color(0f, 1f, 0.5f);
        private readonly Color COLOR_GOOD = new Color(0f, 0.9f, 1f);
        private readonly Color COLOR_MISS = new Color(1f, 0.3f, 0.3f);

        private readonly Dictionary<string, (string main, string sub)> _deathMessages = 
            new Dictionary<string, (string, string)>
        {
            { "Void", ("SWALLOWED BY THE VOID", "The darkness claims another Spark...") },
            { "Lava", ("BURNED TO ASHES", "Too hot to handle!") },
            { "BlackHole", ("CRUSHED BY GRAVITY", "The black hole shows no mercy...") },
            { "OutOfBounds", ("LOST IN SPACE", "You drifted too far from the path...") },
            { "Timeout", ("TIME'S UP", "The Void caught up with you...") },
            { "Trap", ("TRAP TRIGGERED", "Should have watched your step!") },
            { "Fall", ("FELL INTO THE ABYSS", "What goes up must come down...") }
        };

        #endregion

        #region === UNITY LIFECYCLE ===

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            FindAllReferences();
            SetupAllButtons();
            SetupAllSliders();

            Log("HypernovaUIManager initialized");
        }

        private void Start()
        {
            SubscribeToEvents();
            InitializeUIState();
            UpdateCurrencyDisplays();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            UpdateHUDSmooth();
            HandleKeyboardInput();
        }

        #endregion

        #region === REFERANS BULMA ===

        private void FindAllReferences()
        {
            // Paneller
            _mainMenuPanel = FindPanel("MainMenuPanel");
            _gameUIPanel = FindPanel("GameUIPanel");
            _pausePanel = FindPanel("PausePanel");
            _gameOverPanel = FindPanel("GameOverPanel");
            _settingsPanel = FindPanel("SettingsPanel");
            _difficultyPanel = FindPanel("DifficultyPanel");
            _sparksRoomPanel = FindPanel("SparksRoomPanel");
            _odysseyPanel = FindPanel("OdysseyPanel");
            _nexusPanel = FindPanel("NexusPanel");
            _shopPanel = FindPanel("ShopPanel");
            _deathMessagePanel = FindPanel("DeathMessagePanel");
            _rewardPopup = FindPanel("RewardPopup");

            // Butonlar
            _playButton = FindButton("PlayButton");
            _odysseyButton = FindButton("OdysseyButton");
            _sparksRoomButton = FindButton("SparksRoomButton");
            _nexusButton = FindButton("NexusButton");
            _shopButton = FindButton("ShopButton");
            _settingsButton = FindButton("SettingsButton");
            _quitButton = FindButton("QuitButton");
            _pauseButton = FindButton("PauseButton");
            _resumeButton = FindButton("ResumeButton");
            _restartButton = FindButton("RestartButton");
            _pauseSettingsButton = FindButton("PauseSettingsButton");
            _mainMenuButton = FindButton("MainMenuButton");
            _retryButton = FindButton("RetryButton");
            _gameOverMenuButton = FindButton("GameOverMenuButton");
            _settingsBackButton = FindButton("SettingsBackButton");
            _easyButton = FindButton("EasyButton");
            _normalButton = FindButton("NormalButton");
            _hardButton = FindButton("HardButton");
            _difficultyBackButton = FindButton("DifficultyBackButton");
            _sparksRoomBackButton = FindButton("SparksRoomBackButton");
            _odysseyBackButton = FindButton("OdysseyBackButton");
            _nexusBackButton = FindButton("NexusBackButton");
            _shopBackButton = FindButton("ShopBackButton");
            _closeRewardButton = FindButton("CloseRewardButton");

            // Texts
            _starDustText = FindTextByName("StarDustText");
            _nexusTokenText = FindTextByName("NexusTokenText");
            _scoreValueText = FindTextInParent("ScoreDisplay", "Value");
            _heightValueText = FindTextInParent("HeightDisplay", "Value");
            _starDustHUDText = FindTextInParent("StarDustHUD", "Value");
            _comboText = FindTextByName("ComboText");
            _centerMessageText = FindTextByName("CenterMessage");
            _judgmentText = FindTextByName("JudgmentText");
            _finalScoreText = FindTextInParent("FinalScore", "Value");
            _finalHeightText = FindTextInParent("FinalHeight", "Value");
            _bestScoreText = FindTextInParent("BestScore", "Value");
            _starDustEarnedText = FindTextInParent("StarDustEarned", "Value");
            _maxComboText = FindTextInParent("MaxCombo", "Value");
            _deathReasonText = FindTextByName("DeathReasonText");
            _deathMainText = FindTextByName("MainText");
            _deathSubText = FindTextByName("SubText");
            _nexusTokenDisplayText = FindTextByName("TokenDisplay");
            _shopStarDustText = FindTextByName("ShopStarDust");
            _odysseyStarsText = FindTextByName("StarsText");

            // Sliders & Objects
            _voidProximitySlider = FindSliderByName("VoidProximityBar");
            _musicVolumeSlider = FindSliderByName("MusicVolume");
            _sfxVolumeSlider = FindSliderByName("SFXVolume");
            _screenShakeSlider = FindSliderByName("ScreenShake");
            _voidWarningOverlay = FindGameObject("VoidWarningOverlay");
            _newRecordBadge = FindGameObject("NewRecordBadge");

            LogFoundReferences();
        }

        private CanvasGroup FindPanel(string name)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    CanvasGroup cg = child.GetComponent<CanvasGroup>();
                    if (cg == null) cg = child.gameObject.AddComponent<CanvasGroup>();
                    return cg;
                }
            }
            return null;
        }

        private Button FindButton(string name)
        {
            foreach (Button btn in GetComponentsInChildren<Button>(true))
            {
                if (btn.gameObject.name == name) return btn;
            }
            return null;
        }

        private TMP_Text FindTextByName(string name)
        {
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.gameObject.name == name) return text;
            }
            return null;
        }

        private TMP_Text FindTextInParent(string parentName, string childName)
        {
            foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.gameObject.name == childName &&
                    text.transform.parent != null &&
                    text.transform.parent.name == parentName)
                {
                    return text;
                }
            }
            return null;
        }

        private Slider FindSliderByName(string name)
        {
            foreach (Slider slider in GetComponentsInChildren<Slider>(true))
            {
                if (slider.gameObject.name == name) return slider;
                if (slider.transform.parent != null && slider.transform.parent.name == name) return slider;
            }
            return null;
        }

        private GameObject FindGameObject(string name)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t.gameObject;
            }
            return null;
        }

        private void LogFoundReferences()
        {
            int panelCount = 0;
            if (_mainMenuPanel != null) panelCount++;
            if (_gameUIPanel != null) panelCount++;
            if (_pausePanel != null) panelCount++;
            if (_gameOverPanel != null) panelCount++;
            if (_settingsPanel != null) panelCount++;
            if (_difficultyPanel != null) panelCount++;
            if (_sparksRoomPanel != null) panelCount++;
            if (_odysseyPanel != null) panelCount++;
            if (_nexusPanel != null) panelCount++;
            if (_shopPanel != null) panelCount++;
            if (_deathMessagePanel != null) panelCount++;
            if (_rewardPopup != null) panelCount++;

            int buttonCount = GetComponentsInChildren<Button>(true).Length;
            Log($"Found {panelCount}/12 panels, {buttonCount} buttons");
        }

        #endregion

        #region === BUTON SETUP ===

        private void SetupAllButtons()
        {
            SafeAddListener(_playButton, OnPlayClicked);
            SafeAddListener(_odysseyButton, OnOdysseyClicked);
            SafeAddListener(_sparksRoomButton, OnSparksRoomClicked);
            SafeAddListener(_nexusButton, OnNexusClicked);
            SafeAddListener(_shopButton, OnShopClicked);
            SafeAddListener(_settingsButton, OnSettingsClicked);
            SafeAddListener(_quitButton, OnQuitClicked);
            SafeAddListener(_pauseButton, OnPauseClicked);
            SafeAddListener(_resumeButton, OnResumeClicked);
            SafeAddListener(_restartButton, OnRestartClicked);
            SafeAddListener(_pauseSettingsButton, OnSettingsClicked);
            SafeAddListener(_mainMenuButton, OnMainMenuClicked);
            SafeAddListener(_retryButton, OnRestartClicked);
            SafeAddListener(_gameOverMenuButton, OnMainMenuClicked);
            SafeAddListener(_settingsBackButton, OnBackClicked);
            SafeAddListener(_easyButton, () => OnDifficultySelected(0));
            SafeAddListener(_normalButton, () => OnDifficultySelected(1));
            SafeAddListener(_hardButton, () => OnDifficultySelected(2));
            SafeAddListener(_difficultyBackButton, OnBackClicked);
            SafeAddListener(_sparksRoomBackButton, OnBackToMainMenu);
            SafeAddListener(_odysseyBackButton, OnBackToMainMenu);
            SafeAddListener(_nexusBackButton, OnBackToMainMenu);
            SafeAddListener(_shopBackButton, OnBackToMainMenu);
            SafeAddListener(_closeRewardButton, OnCloseRewardPopup);
        }

        private void SafeAddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(action);
            }
        }

        private void SetupAllSliders()
        {
            if (_musicVolumeSlider != null)
            {
                _musicVolumeSlider.value = PlayerPrefs.GetFloat("MusicVolume", 0.8f);
                _musicVolumeSlider.onValueChanged.AddListener(v => PlayerPrefs.SetFloat("MusicVolume", v));
            }
            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.value = PlayerPrefs.GetFloat("SFXVolume", 1f);
                _sfxVolumeSlider.onValueChanged.AddListener(v => PlayerPrefs.SetFloat("SFXVolume", v));
            }
            if (_screenShakeSlider != null)
            {
                _screenShakeSlider.value = PlayerPrefs.GetFloat("ScreenShake", 1f);
                _screenShakeSlider.onValueChanged.AddListener(v => PlayerPrefs.SetFloat("ScreenShake", v));
            }
        }

        #endregion

        #region === EVENT SUBSCRIPTIONS ===

        private void SubscribeToEvents()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnSparkOrbitEntered);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Subscribe<VoidApproachingEvent>(OnVoidApproaching);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochetTriggered);
            Log("Events subscribed");
        }

        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboMilestone);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnSparkOrbitEntered);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Unsubscribe<VoidApproachingEvent>(OnVoidApproaching);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochetTriggered);
        }

        #endregion

        #region === UI STATE ===

        private void InitializeUIState()
        {
            HideAllPanelsImmediate();

            if (GameManager.HasInstance)
                ApplyUIForState(GameManager.Instance.CurrentState);
            else
            {
                ShowPanelImmediate(_mainMenuPanel);
                _currentPanel = _mainMenuPanel;
            }
        }

        private void HideAllPanelsImmediate()
        {
            HidePanelImmediate(_mainMenuPanel);
            HidePanelImmediate(_gameUIPanel);
            HidePanelImmediate(_pausePanel);
            HidePanelImmediate(_gameOverPanel);
            HidePanelImmediate(_settingsPanel);
            HidePanelImmediate(_difficultyPanel);
            HidePanelImmediate(_sparksRoomPanel);
            HidePanelImmediate(_odysseyPanel);
            HidePanelImmediate(_nexusPanel);
            HidePanelImmediate(_shopPanel);
            HidePanelImmediate(_deathMessagePanel);
            HidePanelImmediate(_rewardPopup);
        }

        private void ApplyUIForState(GameState state)
        {
            Log($"UI State: {state}");
            switch (state)
            {
                case GameState.MainMenu: ShowMainMenu(); break;
                case GameState.Playing: ShowGameUI(); break;
                case GameState.Paused: ShowPause(); break;
                case GameState.GameOver: ShowGameOver(); break;
            }
        }

        #endregion

        #region === PANEL MANAGEMENT ===

        public void ShowPanel(CanvasGroup panel, bool addToHistory = true)
        {
            if (panel == null || panel == _currentPanel || _isTransitioning) return;

            if (addToHistory && _currentPanel != null)
                _panelHistory.Push(_currentPanel);

            if (_transitionCoroutine != null)
                StopCoroutine(_transitionCoroutine);

            _transitionCoroutine = StartCoroutine(TransitionPanels(_currentPanel, panel));
            _currentPanel = panel;
        }

        private IEnumerator TransitionPanels(CanvasGroup from, CanvasGroup to)
        {
            _isTransitioning = true;

            if (to != null)
            {
                to.gameObject.SetActive(true);
                to.alpha = 0;
                to.interactable = false;
                to.blocksRaycasts = false;
                if (_useScaleAnimation) to.transform.localScale = Vector3.one * 0.85f;
            }

            float elapsed = 0f;
            while (elapsed < _panelFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = _animationCurve.Evaluate(elapsed / _panelFadeDuration);

                if (from != null)
                {
                    from.alpha = 1f - t;
                    if (_useScaleAnimation) from.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.85f, t);
                }
                if (to != null)
                {
                    to.alpha = t;
                    if (_useScaleAnimation) to.transform.localScale = Vector3.Lerp(Vector3.one * 0.85f, Vector3.one, t);
                }
                yield return null;
            }

            if (from != null)
            {
                from.alpha = 0;
                from.interactable = false;
                from.blocksRaycasts = false;
                from.gameObject.SetActive(false);
                from.transform.localScale = Vector3.one;
            }
            if (to != null)
            {
                to.alpha = 1;
                to.interactable = true;
                to.blocksRaycasts = true;
                to.transform.localScale = Vector3.one;
            }

            _isTransitioning = false;
        }

        private void ShowPanelImmediate(CanvasGroup panel)
        {
            if (panel == null) return;
            panel.gameObject.SetActive(true);
            panel.alpha = 1;
            panel.interactable = true;
            panel.blocksRaycasts = true;
            panel.transform.localScale = Vector3.one;
        }

        private void HidePanelImmediate(CanvasGroup panel)
        {
            if (panel == null) return;
            panel.alpha = 0;
            panel.interactable = false;
            panel.blocksRaycasts = false;
            panel.gameObject.SetActive(false);
        }

        #endregion

        #region === MAIN MENU ===

        public void ShowMainMenu()
        {
            _panelHistory.Clear();
            HideAllPanelsImmediate();
            ShowPanelImmediate(_mainMenuPanel);
            _currentPanel = _mainMenuPanel;
            UpdateCurrencyDisplays();
        }

        private void UpdateCurrencyDisplays()
        {
            int starDust = PlayerPrefs.GetInt("TotalStarDust", 0);
            int nexusTokens = PlayerPrefs.GetInt("NexusTokens", 0);

            if (_starDustText != null) _starDustText.text = $"✨ {FormatNumber(starDust)}";
            if (_shopStarDustText != null) _shopStarDustText.text = $"✨ {FormatNumber(starDust)}";
            if (_nexusTokenText != null) _nexusTokenText.text = $"🔷 {FormatNumber(nexusTokens)}";
            if (_nexusTokenDisplayText != null) _nexusTokenDisplayText.text = $"🔷 {FormatNumber(nexusTokens)}";
        }

        #endregion

        #region === GAME UI ===

        public void ShowGameUI()
        {
            HideAllPanelsImmediate();
            ShowPanelImmediate(_gameUIPanel);
            _currentPanel = _gameUIPanel;
            ResetGameHUD();
        }

        private void ResetGameHUD()
        {
            _displayedScore = 0; _targetScore = 0;
            _displayedHeight = 0; _targetHeight = 0;
            _displayedStarDust = 0; _targetStarDust = 0;
            _currentCombo = 0; _maxCombo = 0;
            _sessionStarDustEarned = 0;

            if (_scoreValueText != null) _scoreValueText.text = "0";
            if (_heightValueText != null) _heightValueText.text = "0m";
            if (_starDustHUDText != null) _starDustHUDText.text = "0";
            if (_comboText != null)
            {
                _comboText.text = "";
                CanvasGroup cg = _comboText.GetComponentInParent<CanvasGroup>();
                if (cg != null) cg.alpha = 0;
            }
            if (_voidProximitySlider != null) _voidProximitySlider.value = 0;
            if (_voidWarningOverlay != null) _voidWarningOverlay.SetActive(false);
        }

        private void UpdateHUDSmooth()
        {
            if (_displayedScore != _targetScore)
            {
                _displayedScore = (int)Mathf.MoveTowards(_displayedScore, _targetScore,
                    Mathf.Max(1, Mathf.Abs(_targetScore - _displayedScore) * Time.deltaTime * 5));
                if (_scoreValueText != null) _scoreValueText.text = FormatNumber(_displayedScore);
            }
            if (_displayedHeight != _targetHeight)
            {
                _displayedHeight = (int)Mathf.MoveTowards(_displayedHeight, _targetHeight,
                    Mathf.Max(1, Mathf.Abs(_targetHeight - _displayedHeight) * Time.deltaTime * 8));
                if (_heightValueText != null) _heightValueText.text = $"{_displayedHeight}m";
            }
            if (_displayedStarDust != _targetStarDust)
            {
                _displayedStarDust = (int)Mathf.MoveTowards(_displayedStarDust, _targetStarDust,
                    Mathf.Max(1, Mathf.Abs(_targetStarDust - _displayedStarDust) * Time.deltaTime * 3));
                if (_starDustHUDText != null) _starDustHUDText.text = FormatNumber(_displayedStarDust);
            }
        }

        #endregion

        #region === PAUSE ===

        public void ShowPause()
        {
            ShowPanelImmediate(_pausePanel);
        }

        public void HidePause()
        {
            HidePanelImmediate(_pausePanel);
        }

        #endregion

        #region === GAME OVER ===

        public void ShowGameOver()
        {
            HidePanelImmediate(_gameUIPanel);
            HidePanelImmediate(_deathMessagePanel);
            UpdateGameOverStats();
            ShowPanelImmediate(_gameOverPanel);
            _currentPanel = _gameOverPanel;
            SaveSessionStarDust();
        }

        private void UpdateGameOverStats()
        {
            int score = _targetScore;
            int height = _targetHeight;
            int bestScore = PlayerPrefs.GetInt("BestScore", 0);
            bool isNewRecord = score > bestScore;

            if (isNewRecord)
            {
                bestScore = score;
                PlayerPrefs.SetInt("BestScore", bestScore);
                PlayerPrefs.Save();
            }

            if (_finalScoreText != null) _finalScoreText.text = FormatNumber(score);
            if (_finalHeightText != null) _finalHeightText.text = $"{height}m";
            if (_bestScoreText != null) _bestScoreText.text = FormatNumber(bestScore);
            if (_newRecordBadge != null) _newRecordBadge.SetActive(isNewRecord);
            if (_starDustEarnedText != null) _starDustEarnedText.text = $"+{_sessionStarDustEarned}";
            if (_maxComboText != null) _maxComboText.text = $"x{_maxCombo}";
            if (_deathReasonText != null && _deathMessages.TryGetValue(_lastDeathReason, out var msg))
                _deathReasonText.text = msg.main;
        }

        private void SaveSessionStarDust()
        {
            int total = PlayerPrefs.GetInt("TotalStarDust", 0) + _sessionStarDustEarned;
            PlayerPrefs.SetInt("TotalStarDust", total);
            PlayerPrefs.Save();
        }

        #endregion

        #region === DEATH MESSAGE ===

        private void ShowDeathMessage(string reason)
        {
            _lastDeathReason = reason;
            if (_deathMessagePanel == null) return;

            if (_deathMessages.TryGetValue(reason, out var msg))
            {
                if (_deathMainText != null) _deathMainText.text = msg.main;
                if (_deathSubText != null) _deathSubText.text = msg.sub;
            }
            else
            {
                if (_deathMainText != null) _deathMainText.text = "GAME OVER";
                if (_deathSubText != null) _deathSubText.text = "The journey ends here...";
            }

            ShowPanelImmediate(_deathMessagePanel);
            StartCoroutine(DelayedGameOver(2f));
        }

        private IEnumerator DelayedGameOver(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ShowGameOver();
        }

        #endregion

        #region === JUDGMENT ===

        public void ShowJudgment(string text, Color color, float scale = 1f)
        {
            if (_judgmentText == null) return;
            if (_judgmentCoroutine != null) StopCoroutine(_judgmentCoroutine);
            _judgmentCoroutine = StartCoroutine(JudgmentAnimation(text, color, scale));
        }

        private IEnumerator JudgmentAnimation(string text, Color color, float scale)
        {
            _judgmentText.text = text;
            _judgmentText.color = color;
            _judgmentText.gameObject.SetActive(true);

            CanvasGroup cg = _judgmentText.GetComponent<CanvasGroup>();
            if (cg == null) cg = _judgmentText.gameObject.AddComponent<CanvasGroup>();

            // Pop in
            float elapsed = 0f;
            while (elapsed < 0.08f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.08f;
                cg.alpha = t;
                _judgmentText.transform.localScale = Vector3.one * Mathf.Lerp(scale * 1.5f, scale, t);
                yield return null;
            }

            yield return new WaitForSeconds(_judgmentDuration * 0.5f);

            // Fade out
            elapsed = 0f;
            while (elapsed < _judgmentDuration * 0.4f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (_judgmentDuration * 0.4f);
                cg.alpha = 1 - t;
                yield return null;
            }

            cg.alpha = 0;
            _judgmentText.gameObject.SetActive(false);
        }

        private void UpdateComboDisplay(int combo)
        {
            _currentCombo = combo;
            if (combo > _maxCombo) _maxCombo = combo;

            if (_comboText == null) return;

            CanvasGroup comboCG = _comboText.GetComponentInParent<CanvasGroup>();

            if (combo <= 1)
            {
                if (comboCG != null) comboCG.alpha = 0;
                return;
            }

            _comboText.text = $"x{combo}";
            if (comboCG != null) comboCG.alpha = 1;

            StartCoroutine(PunchScale(_comboText.transform, 1.3f, 0.12f));

            if (_comboFadeCoroutine != null) StopCoroutine(_comboFadeCoroutine);
            _comboFadeCoroutine = StartCoroutine(ComboFadeOut(comboCG));
        }

        private IEnumerator ComboFadeOut(CanvasGroup cg)
        {
            yield return new WaitForSeconds(2f);
            if (cg == null) yield break;

            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                cg.alpha = 1f - (elapsed / 0.5f);
                yield return null;
            }
            cg.alpha = 0;
        }

        private IEnumerator PunchScale(Transform target, float scale, float duration)
        {
            if (target == null) yield break;

            float half = duration * 0.5f;
            float elapsed = 0f;

            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(Vector3.one, Vector3.one * scale, elapsed / half);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(Vector3.one * scale, Vector3.one, elapsed / half);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        #endregion

        #region === BUTTON HANDLERS ===

        private void OnPlayClicked()
        {
            Log("Play clicked");
            ShowPanel(_difficultyPanel);
        }

        private void OnDifficultySelected(int level)
        {
            Log($"Difficulty: {level}");
            PlayerPrefs.SetInt("SelectedDifficulty", level);
            ResetGameHUD();

            if (GameManager.HasInstance)
                GameManager.Instance.StartGame(GameMode.Endless);
            else
                ShowGameUI();
        }

        private void OnOdysseyClicked() { Log("Odyssey"); ShowPanel(_odysseyPanel); }
        private void OnSparksRoomClicked() { Log("SparksRoom"); ShowPanel(_sparksRoomPanel); }
        private void OnNexusClicked() { Log("Nexus"); ShowPanel(_nexusPanel); UpdateCurrencyDisplays(); }
        private void OnShopClicked() { Log("Shop"); ShowPanel(_shopPanel); UpdateCurrencyDisplays(); }
        private void OnSettingsClicked() { Log("Settings"); ShowPanel(_settingsPanel); }

        private void OnQuitClicked()
        {
            Log("Quit");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnPauseClicked()
        {
            Log("Pause");
            if (GameManager.HasInstance) GameManager.Instance.PauseGame();
            else ShowPause();
        }

        private void OnResumeClicked()
        {
            Log("Resume");
            if (GameManager.HasInstance) GameManager.Instance.ResumeGame();
            HidePause();
        }

        private void OnRestartClicked()
        {
            Log("Restart");
            Time.timeScale = 1f;
            HidePause();
            ResetGameHUD();

            if (GameManager.HasInstance)
                GameManager.Instance.RestartGame();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnMainMenuClicked()
        {
            Log("MainMenu");
            Time.timeScale = 1f;
            SaveSessionStarDust();

            if (GameManager.HasInstance) GameManager.Instance.GoToMainMenu();
            else ShowMainMenu();
        }

        private void OnBackClicked()
        {
            Log("Back");
            if (_panelHistory.Count > 0)
                ShowPanel(_panelHistory.Pop(), false);
            else
                ShowMainMenu();
        }

        private void OnBackToMainMenu()
        {
            Log("BackToMain");
            ShowMainMenu();
        }

        private void OnCloseRewardPopup()
        {
            HidePanelImmediate(_rewardPopup);
        }

        #endregion

        #region === EVENT HANDLERS ===

        private void OnGameStateChanged(GameStateChangedEvent evt) => ApplyUIForState(evt.NewState);

        private void OnHeightChanged(HeightChangedEvent evt)
        {
            _targetHeight = Mathf.FloorToInt(evt.CurrentHeight);
            _targetScore = _targetHeight * 10 + (_currentCombo * 50);
            if (GameManager.HasInstance) GameManager.Instance.SetMaxHeight(evt.CurrentHeight);
        }

        private void OnLootCollected(LootCollectedEvent evt)
        {
            if (evt.Type == LootType.StarDust)
            {
                _targetStarDust += evt.Amount;
                _sessionStarDustEarned += evt.Amount;
                _targetScore += evt.Amount * 10;
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            string reason = !string.IsNullOrEmpty(evt.DeathReason) ? evt.DeathReason : "Void";
            _currentCombo = 0;
            ShowDeathMessage(reason);
        }

        private void OnComboMilestone(ComboMilestoneEvent evt)
        {
            UpdateComboDisplay(evt.ComboCount);
            if (evt.ComboCount >= 50) ShowJudgment($"LEGENDARY x{evt.ComboCount}!", new Color(1f, 0.5f, 0f), 1.5f);
            else if (evt.ComboCount >= 25) ShowJudgment($"AMAZING x{evt.ComboCount}!", COLOR_PERFECT, 1.3f);
            else if (evt.ComboCount >= 10) ShowJudgment($"GREAT x{evt.ComboCount}!", COLOR_GREAT, 1.2f);
            else if (evt.ComboCount >= 5) ShowJudgment($"NICE x{evt.ComboCount}!", COLOR_GOOD, 1.1f);
        }

        private void OnSparkOrbitEntered(SparkOrbitEnteredEvent evt)
        {
            _currentCombo++;
            UpdateComboDisplay(_currentCombo);
            _targetScore += 100 * _currentCombo;
        }

        private void OnPerfectLaunch(PerfectLaunchEvent evt)
        {
            ShowJudgment("PERFECT!", COLOR_PERFECT, 1.4f);
            _targetScore += 500;
        }

        private void OnVoidApproaching(VoidApproachingEvent evt)
        {
            if (_voidProximitySlider != null) _voidProximitySlider.value = evt.ProximityNormalized;

            if (_voidWarningOverlay != null)
            {
                bool show = evt.ProximityNormalized > 0.6f;
                _voidWarningOverlay.SetActive(show);
                if (show)
                {
                    Image img = _voidWarningOverlay.GetComponent<Image>();
                    if (img != null)
                    {
                        Color c = img.color;
                        c.a = Mathf.Lerp(0f, 0.5f, (evt.ProximityNormalized - 0.6f) / 0.4f);
                        img.color = c;
                    }
                }
            }
        }

        private void OnRicochetTriggered(RicochetTriggeredEvent evt)
        {
            _currentCombo = evt.ComboCount;
            UpdateComboDisplay(_currentCombo);
            _targetScore += 200 * evt.ComboCount;
            ShowJudgment($"RICOCHET x{evt.ComboCount}!", COLOR_GREAT, 1.2f);
        }

        #endregion

        #region === KEYBOARD ===

        private void HandleKeyboardInput()
        {
            // UnityEngine.Input kullanıyoruz - namespace çakışmasını önlemek için tam yol
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                if (_currentPanel == _pausePanel) OnResumeClicked();
                else if (_currentPanel == _settingsPanel || _currentPanel == _sparksRoomPanel ||
                         _currentPanel == _odysseyPanel || _currentPanel == _nexusPanel ||
                         _currentPanel == _shopPanel || _currentPanel == _difficultyPanel)
                    OnBackClicked();
                else if (_currentPanel == _gameUIPanel) OnPauseClicked();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.R))
            {
                if (_currentPanel == _gameOverPanel || _currentPanel == _pausePanel)
                    OnRestartClicked();
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetKeyDown(KeyCode.Return))
            {
                if (_currentPanel == _mainMenuPanel) OnPlayClicked();
            }
        }

        #endregion

        #region === PUBLIC API ===

        public void ShowCenterMessage(string message, float duration = 2f)
        {
            if (_centerMessageText == null) return;
            StartCoroutine(CenterMessageRoutine(message, duration));
        }

        private IEnumerator CenterMessageRoutine(string message, float duration)
        {
            _centerMessageText.text = message;
            _centerMessageText.gameObject.SetActive(true);

            CanvasGroup cg = _centerMessageText.GetComponent<CanvasGroup>();
            if (cg == null) cg = _centerMessageText.gameObject.AddComponent<CanvasGroup>();

            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = elapsed / 0.2f;
                yield return null;
            }

            yield return new WaitForSecondsRealtime(duration);

            elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = 1f - (elapsed / 0.2f);
                yield return null;
            }

            _centerMessageText.gameObject.SetActive(false);
        }

        public void ShowRewardPopup(string title, string desc, string reward)
        {
            if (_rewardPopup == null) return;
            ShowPanelImmediate(_rewardPopup);
        }

        #endregion

        #region === HELPERS ===

        private string FormatNumber(int num)
        {
            if (num >= 1000000) return $"{num / 1000000f:F1}M";
            if (num >= 1000) return $"{num / 1000f:F1}K";
            return num.ToString("N0");
        }

        private void Log(string msg)
        {
            if (_showDebugLogs) Debug.Log($"[UI] {msg}");
        }

        #endregion
    }
}