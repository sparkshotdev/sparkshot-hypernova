using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class BackgroundController : MonoBehaviour
    {
        [Header("=== RENK GEÇİŞİ ===")]
        [SerializeField] private Color _startColor = new Color(0.05f, 0.05f, 0.15f);
        [SerializeField] private Color _midColor = new Color(0.1f, 0.05f, 0.2f);
        [SerializeField] private Color _endColor = new Color(0.02f, 0.02f, 0.08f);
        [SerializeField] private float _colorChangeRate = 0.005f;

        private Transform _player;
        private Camera _camera;
        private float _startY;

        private void Start()
        {
            _camera = Camera.main;

            var spark = FindFirstObjectByType<Gameplay.SparkController>();
            if (spark != null)
            {
                _player = spark.transform;
                _startY = _player.position.y;
            }

            if (_camera != null)
            {
                _camera.backgroundColor = _startColor;
            }
        }

        private void LateUpdate()
        {
            if (_player == null || _camera == null) return;
            UpdateSkyColor();
        }

        private void UpdateSkyColor()
        {
            float height = Mathf.Max(0, _player.position.y - _startY);
            float t = Mathf.Clamp01(height * _colorChangeRate);

            Color skyColor;
            if (t < 0.5f)
            {
                skyColor = Color.Lerp(_startColor, _midColor, t * 2f);
            }
            else
            {
                skyColor = Color.Lerp(_midColor, _endColor, (t - 0.5f) * 2f);
            }

            _camera.backgroundColor = skyColor;
        }
    }
}