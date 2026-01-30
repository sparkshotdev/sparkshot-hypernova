// ============================================================================
// SPARKSHOT: HYPERNOVA - OBELISK STUDIOS
// GameUI.cs - Oyun Arayüzü (TEMİZ VERSİYON)
// ============================================================================

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SparkShot.Core;

namespace SparkShot.UI
{
    public class GameUI : MonoBehaviour
    {
        [Header("=== PANELLER ===")]
        [SerializeField] private GameObject _gamePanel;
        [SerializeField] private GameObject _gameOverPanel;
        [SerializeField] private GameObject _pausePanel;

        [Header("=== GAME OVER UI ===")]
        [SerializeField] private TextMeshProUGUI _finalScoreText;
        [SerializeField] private TextMeshProUGUI _highScoreText;
        [SerializeField] private TextMeshProUGUI _comboText;

        [Header("=== BUTONLAR ===")]
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _resumeButton;

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);

            _restartButton?.onClick.AddListener(OnRestartClicked);
            _menuButton?.onClick.AddListener(OnMenuClicked);
            _resumeButton?.onClick.AddListener(OnResumeClicked);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);

            _restartButton?.onClick.RemoveListener(OnRestartClicked);
            _menuButton?.onClick.RemoveListener(OnMenuClicked);
            _resumeButton?.onClick.RemoveListener(OnResumeClicked);
        }

        private void Start()
        {
            // Başlangıçta game panel açık
            ShowGamePanel();
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            switch (e.NewState)
            {
                case GameState.Playing:
                    ShowGamePanel();
                    break;
                case GameState.Paused:
                    ShowPausePanel();
                    break;
                case GameState.GameOver:
                    ShowGameOverPanel();
                    break;
                case GameState.MainMenu:
                    HideAllPanels();
                    break;
            }
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            UpdateGameOverUI();
        }

        private void UpdateGameOverUI()
        {
            if (!GameManager.HasInstance) return;

            int score = GameManager.Instance.CurrentScore;
            int highScore = GameManager.Instance.GetHighScore();
            int combo = GameManager.Instance.RicochetCombo;

            if (_finalScoreText != null)
                _finalScoreText.text = $"Skor: {score}";

            if (_highScoreText != null)
            {
                if (score >= highScore)
                {
                    _highScoreText.text = "🎉 YENİ REKOR!";
                    _highScoreText.color = Color.yellow;
                }
                else
                {
                    _highScoreText.text = $"En Yüksek: {highScore}";
                    _highScoreText.color = Color.white;
                }
            }

            if (_comboText != null)
                _comboText.text = $"Max Combo: {combo}";
        }

        // === PANEL CONTROL ===

        private void ShowGamePanel()
        {
            _gamePanel?.SetActive(true);
            _gameOverPanel?.SetActive(false);
            _pausePanel?.SetActive(false);
        }

        private void ShowGameOverPanel()
        {
            _gamePanel?.SetActive(false);
            _gameOverPanel?.SetActive(true);
            _pausePanel?.SetActive(false);
        }

        private void ShowPausePanel()
        {
            _pausePanel?.SetActive(true);
        }

        private void HideAllPanels()
        {
            _gamePanel?.SetActive(false);
            _gameOverPanel?.SetActive(false);
            _pausePanel?.SetActive(false);
        }

        // === BUTTONS ===

        private void OnRestartClicked()
        {
            GameManager.Instance?.RestartGame();
        }

        private void OnMenuClicked()
        {
            GameManager.Instance?.GoToMainMenu();
        }

        private void OnResumeClicked()
        {
            GameManager.Instance?.ResumeGame();
        }
    }
}