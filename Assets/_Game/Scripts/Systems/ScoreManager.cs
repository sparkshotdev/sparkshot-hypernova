using UnityEngine;
using UnityEngine.UI;
using TMPro;  // ← BU SATIRI EKLEYİN
using SparkShot.Core;
using System.Collections;
using SparkShot.Systems.Difficulty;
namespace SparkShot.Systems
{
    public class ScoreManager : Singleton<ScoreManager>
    {
        [Header("=== SKOR ===")]
        [SerializeField] private int _currentScore;
        [SerializeField] private int _highScore;

        [Header("=== PARA ===")]
        [SerializeField] private int _starDust;
        [SerializeField] private int _nebulaShard;
        [SerializeField] private int _voidEssence;

        [Header("=== ÇARPANLAR ===")]
        [SerializeField] private int _heightScoreMultiplier = 10;
        [SerializeField] private int _ricochetBonus = 100;

        public int CurrentScore => _currentScore;
        public int HighScore => _highScore;
        public int StarDust => _starDust;

        private float _lastHeight;

        protected override void OnSingletonAwake()
        {
            LoadHighScore();
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<HeightChangedEvent>(OnHeightChanged);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            base.OnDestroy();
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            float multiplier = DifficultyManager.HasInstance ? DifficultyManager.Instance.LootMultiplier : 1f;
            float scoreMult = DifficultyManager.HasInstance ? DifficultyManager.Instance.ScoreMultiplier : 1f;

            int amount = Mathf.RoundToInt(e.Amount * multiplier);
            int scoreAmount = Mathf.RoundToInt(e.Amount * scoreMult);

            // ✅ DÜZELTILDI: Enum karşılaştırması
            switch (e.LootType)
            {
                case LootType.StarDust:
                    _starDust += amount;
                    break;
                case LootType.NebulaShard:
                    _nebulaShard += amount;
                    break;
                case LootType.VoidEssence:
                    _voidEssence += amount;
                    break;
            }

            _currentScore += scoreAmount;
        }

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            float scoreMult = DifficultyManager.HasInstance ? DifficultyManager.Instance.ScoreMultiplier : 1f;
            int bonus = Mathf.RoundToInt(_ricochetBonus * e.ComboCount * scoreMult);
            _currentScore += bonus;
        }

        private void OnHeightChanged(HeightChangedEvent e)
        {
            float heightDiff = e.CurrentHeight - _lastHeight;
            if (heightDiff > 0.5f)
            {
                int heightScore = Mathf.FloorToInt(heightDiff * _heightScoreMultiplier);
                _currentScore += heightScore;
                _lastHeight = e.CurrentHeight;
            }
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            if (_currentScore > _highScore)
            {
                _highScore = _currentScore;
                SaveHighScore();
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing && 
               (e.PreviousState == GameState.GameOver || e.PreviousState == GameState.MainMenu))
            {
                ResetScore();
            }
        }

        public void ResetScore()
        {
            _currentScore = 0;
            _lastHeight = 0f;
        }

        private void LoadHighScore()
        {
            _highScore = PlayerPrefs.GetInt("HighScore", 0);
            _starDust = PlayerPrefs.GetInt("StarDust", 0);
            _nebulaShard = PlayerPrefs.GetInt("NebulaShard", 0);
            _voidEssence = PlayerPrefs.GetInt("VoidEssence", 0);
        }

        private void SaveHighScore()
        {
            PlayerPrefs.SetInt("HighScore", _highScore);
            PlayerPrefs.SetInt("StarDust", _starDust);
            PlayerPrefs.SetInt("NebulaShard", _nebulaShard);
            PlayerPrefs.SetInt("VoidEssence", _voidEssence);
            PlayerPrefs.Save();
        }
    
    [SerializeField] private TextMeshProUGUI _comboText;
        public void OnComboChanged(int newCombo)
        
    {
       if (_comboText != null)
        StartCoroutine(PunchScale(_comboText.transform));
        }

    private IEnumerator PunchScale(Transform target)
    {
        Vector3 original = target.localScale;
        target.localScale = original * 1.3f;
        
        float elapsed = 0f;
        while (elapsed < 0.15f)
        {
            elapsed += Time.deltaTime;
            target.localScale = Vector3.Lerp(original * 1.3f, original, elapsed / 0.15f);
            yield return null;
        }
        target.localScale = original;
    }
}
}
