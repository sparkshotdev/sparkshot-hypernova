// TitleAnimation.cs - Title Text'e ekle
using UnityEngine;
using TMPro;
using System.Collections;

namespace SparkShot.UI
{
    public class TitleAnimation : MonoBehaviour
    {
        [Header("=== REFERANS ===")]
        [SerializeField] private TextMeshProUGUI _titleText;
        
        [Header("=== ANİMASYON ===")]
        [SerializeField] private float _pulseSpeed = 2f;
        [SerializeField] private float _pulseAmount = 0.1f;
        [SerializeField] private bool _rainbowMode = true;
        
        private Vector3 _originalScale;
        private float _hue = 0f;
        
        private void Start()
        {
            if (_titleText == null)
                _titleText = GetComponent<TextMeshProUGUI>();
                
            if (_titleText != null)
            {
                _originalScale = _titleText.transform.localScale;
                
                // Başlangıç animasyonu
                StartCoroutine(IntroAnimation());
            }
        }
        
        private void Update()
        {
            if (_titleText == null) return;
            
            // Nefes alma efekti (pulse)
            float pulse = 1f + Mathf.Sin(Time.time * _pulseSpeed) * _pulseAmount;
            _titleText.transform.localScale = _originalScale * pulse;
            
            // Gökkuşağı renk değişimi
            if (_rainbowMode)
            {
                _hue += Time.deltaTime * 0.1f;
                if (_hue > 1f) _hue = 0f;
                _titleText.color = Color.HSVToRGB(_hue, 0.8f, 1f);
            }
        }
        
        private IEnumerator IntroAnimation()
        {
            // Başlangıçta küçük
            _titleText.transform.localScale = Vector3.zero;
            
            // Büyüyerek gel (bounce)
            float elapsed = 0f;
            float duration = 0.5f;
            
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                
                // Ease Out Back (bounce efekti)
                float overshoot = 1.70158f;
                t = 1f + (overshoot + 1f) * Mathf.Pow(t - 1f, 3f) + overshoot * Mathf.Pow(t - 1f, 2f);
                
                _titleText.transform.localScale = _originalScale * t;
                yield return null;
            }
            
            _titleText.transform.localScale = _originalScale;
        }
    }
}