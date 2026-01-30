// ScoreDisplay.cs - Canvas'a ekle
using UnityEngine;
using TMPro;
using SparkShot.Core;
using SparkShot.Systems;

namespace SparkShot.UI
{
    public class ScoreDisplay : MonoBehaviour
    {
        [Header("=== REFERANSLAR ===")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _highScoreText;
        [SerializeField] private TextMeshProUGUI _heightText;
        
        [Header("=== ANIMASYON ===")]
        [SerializeField] private float _countSpeed = 5f; // Sayı kayma hızı
        
        private int _displayedScore = 0;
        private int _targetScore = 0;
        
        private void Start()
        {
            // High score'u göster
            UpdateHighScore();
        }
        
        private void Update()
        {
            // Gerçek skoru al
            if (ScoreManager.HasInstance)
            {
                _targetScore = ScoreManager.Instance.CurrentScore;
            }
            else if (GameManager.HasInstance)
            {
                _targetScore = GameManager.Instance.CurrentScore;
            }
            
            // Skor kayarak artsın (satisfying!)
            if (_displayedScore != _targetScore)
            {
                int diff = _targetScore - _displayedScore;
                int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(diff) * _countSpeed * Time.deltaTime));
                
                if (diff > 0)
                    _displayedScore = Mathf.Min(_displayedScore + step, _targetScore);
                else
                    _displayedScore = Mathf.Max(_displayedScore - step, _targetScore);
                
                UpdateScoreText();
            }
            
            // Yüksekliği güncelle
            UpdateHeightText();
        }
        
        private void UpdateScoreText()
        {
            if (_scoreText != null)
            {
                _scoreText.text = $"{_displayedScore:N0}"; // 1,234,567 formatı
                
                // Yeni rekor mu?
                int highScore = PlayerPrefs.GetInt("HighScore", 0);
                if (_displayedScore > highScore)
                {
                    _scoreText.color = Color.yellow; // ALTIN RENK = YENİ REKOR!
                }
            }
        }
        
        private void UpdateHighScore()
        {
            if (_highScoreText != null)
            {
                int highScore = PlayerPrefs.GetInt("HighScore", 0);
                _highScoreText.text = $"BEST: {highScore:N0}";
            }
        }
        
        private void UpdateHeightText()
        {
            if (_heightText != null && GameManager.HasInstance)
            {
                float height = GameManager.Instance.MaxHeight;
                _heightText.text = $"{height:F0}m"; // 150m formatı
            }
        }
    }
}