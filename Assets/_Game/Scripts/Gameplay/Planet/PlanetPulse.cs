using UnityEngine;

namespace SparkShot.Gameplay
{
    /// <summary>
    /// Gezegenlere canlılık ve ışık efekti verir (Parıl Parıl)
    /// </summary>
    public class PlanetPulse : MonoBehaviour
    {
        [Header("=== NABIZ EFEKTİ ===")]
        [SerializeField] private float _pulseSpeed = 1.5f;
        [Range(0f, 0.2f)]
        [SerializeField] private float _scaleAmount = 0.05f;
        [Range(0.1f, 0.6f)]
        [SerializeField] private float _emissionPulseAmount = 0.4f;

        [Header("=== RENKLER ===")]
        [SerializeField] private Color _pulseColorStart = Color.white;
        [SerializeField] private Color _pulseColorEnd = Color.cyan;

        private Vector3 _originalScale;
        private Material _material;
        private Color _originalEmission;
        private float _randomOffset;

        // Public API
        public void Initialize(float speed, Color glowColor)
        {
            _pulseSpeed = speed;
            _pulseColorStart = glowColor;
            
            // Renk tonunu hafif değiştir (parıl efekti için)
            _pulseColorEnd = new Color(
                Mathf.Clamp01(glowColor.r + 0.2f),
                Mathf.Clamp01(glowColor.g + 0.2f),
                Mathf.Clamp01(glowColor.b + 0.2f)
            );
        }

        private void Start()
        {
            _originalScale = transform.localScale;
            _randomOffset = Random.Range(0f, Mathf.PI * 2f);

            // Material referansı al
            Renderer renderer = GetComponent<Renderer>();
            if (renderer != null)
            {
                _material = renderer.material;

                // Emission kaydet
                if (_material.HasProperty("_EmissionColor"))
                {
                    _originalEmission = _material.GetColor("_EmissionColor");
                }
            }
        }

        private void Update()
        {
            if (_material == null) return;

            // Sinüs dalgisiyle nabız hesapla
            float pulse = Mathf.Sin((Time.time * _pulseSpeed * 2f) + _randomOffset);
            
            // Scale pulse (Nefes alma)
            float scaleMod = 1f + (pulse * 0.5f + 0.5f) * _scaleAmount; // Normaliz (-1 to 1)
            transform.localScale = _originalScale * scaleMod;

            // Emission pulse (Parılma efekti)
            if (_material.HasProperty("_EmissionColor"))
            {
                float emissionMod = 1f + pulse * _emissionPulseAmount;
                
                // Renk değişimi (Start -> End)
                Color currentEmission = Color.Lerp(_originalEmission, _pulseColorEnd, (pulse + 1f) * 0.5f);
                
                _material.SetColor("_EmissionColor", currentEmission * emissionMod * 2f);
            }
        }

        private void OnDestroy()
        {
            // Material temizle (Memory leak önlemi)
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}