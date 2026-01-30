// ButtonStyle.cs - Butona hover/press efekti
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SparkShot.UI
{
    public class ButtonStyle : MonoBehaviour, 
        IPointerEnterHandler, IPointerExitHandler, 
        IPointerDownHandler, IPointerUpHandler
    {
        [Header("=== SCALE ===")]
        [SerializeField] private float _hoverScale = 1.08f;
        [SerializeField] private float _pressScale = 0.95f;
        [SerializeField] private float _animSpeed = 12f;
        
        [Header("=== RENK ===")]
        [SerializeField] private Color _normalColor = new Color(0f, 0.85f, 1f, 1f);
        [SerializeField] private Color _hoverColor = new Color(0.2f, 1f, 1f, 1f);
        [SerializeField] private Color _pressColor = new Color(0f, 0.6f, 0.8f, 1f);
        
        private Vector3 _originalScale;
        private Vector3 _targetScale;
        private Color _targetColor;
        private Image _image;
        
        void Awake()
        {
            _originalScale = transform.localScale;
            _targetScale = _originalScale;
            _targetColor = _normalColor;
            _image = GetComponent<Image>();
        }
        
        void Update()
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale, 
                _targetScale, 
                Time.unscaledDeltaTime * _animSpeed
            );
            
            if (_image != null)
            {
                _image.color = Color.Lerp(
                    _image.color, 
                    _targetColor, 
                    Time.unscaledDeltaTime * _animSpeed
                );
            }
        }
        
        public void OnPointerEnter(PointerEventData e)
        {
            _targetScale = _originalScale * _hoverScale;
            _targetColor = _hoverColor;
        }
        
        public void OnPointerExit(PointerEventData e)
        {
            _targetScale = _originalScale;
            _targetColor = _normalColor;
        }
        
        public void OnPointerDown(PointerEventData e)
        {
            _targetScale = _originalScale * _pressScale;
            _targetColor = _pressColor;
        }
        
        public void OnPointerUp(PointerEventData e)
        {
            _targetScale = _originalScale * _hoverScale;
            _targetColor = _hoverColor;
        }
    }
}