// ComboDisplay.cs - Canvas'a ekle
using UnityEngine;
using TMPro;
using SparkShot.Core;

namespace SparkShot.UI
{
    public class ComboDisplay : MonoBehaviour
    {
        [Header("=== REFERANSLAR ===")]
        [SerializeField] private TextMeshProUGUI _comboText;
        
        [Header("=== AYARLAR ===")]
        [SerializeField] private float _punchScale = 1.5f;
        [SerializeField] private float _fadeDelay = 1.5f;
        
        private int _currentCombo = 0;
        private float _lastHitTime;
        
        private void Start()
        {
            // Başlangıçta gizle
            if (_comboText != null)
                _comboText.gameObject.SetActive(false);
                
            // Event'leri dinle
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
        }
        
        private void OnDestroy()
        {
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
        }
        
        private void Update()
        {
            // Combo timeout - 2 saniye vuruş olmazsa sıfırla
            if (_currentCombo > 0 && Time.time - _lastHitTime > _fadeDelay)
            {
                _currentCombo = 0;
                if (_comboText != null)
                    _comboText.gameObject.SetActive(false);
            }
        }
        
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            _currentCombo = e.ComboCount;
            _lastHitTime = Time.time;
            
            if (_comboText == null) return;
            
            // Sadece 2+ combo'da göster
            if (_currentCombo >= 2)
            {
                _comboText.gameObject.SetActive(true);
                _comboText.text = $"COMBO x{_currentCombo}";
                
                // Renk: Combo'ya göre değişsin
                _comboText.color = _currentCombo switch
                {
                    >= 10 => Color.red,      // 10+ KIRMIZI (EFSANE!)
                    >= 5 => Color.yellow,    // 5+ SARI
                    >= 3 => Color.cyan,      // 3+ CYAN
                    _ => Color.white
                };
                
                // PUNCH! Animasyon
                UIJuice.PunchScale(_comboText.transform, _punchScale, 0.15f);
            }
        }
    }
}