// ============================================================================
// SPARKSHOT: HYPERNOVA - CAMERA JUICE
// Celâleddin Paşa V6.0 - Production Ready
// Smooth Zoom Effects - Butter Smooth - NO SHAKE
// ============================================================================

using UnityEngine;

namespace SparkShot.Juice
{
    public class CameraJuice : MonoBehaviour
    {
        // ====================================================================
        // SETTINGS
        // ====================================================================
        
        [Header("=== ZOOM SETTINGS ===")]
        [Tooltip("Base orthographic size")]
        [SerializeField] private float _baseZoom = 12f;
        
        [Tooltip("How fast zoom returns to base")]
        [SerializeField] private float _zoomRecoverSpeed = 8f;
        
        [Tooltip("Maximum zoom change")]
        [SerializeField] private float _maxZoomDelta = 2f;
        
        // ====================================================================
        // PRIVATE FIELDS
        // ====================================================================
        
        private Camera _camera;
        private float _currentZoomOffset = 0f;
        private float _targetZoomOffset = 0f;
        private float _zoomVelocity = 0f;
        private float _dangerZoomOffset = 0f;
        private float _recoverSpeedOverride = -1f;
        
        // ====================================================================
        // UNITY LIFECYCLE
        // ====================================================================
        
        private void Awake()
        {
            _camera = Camera.main;
            
            if (_camera != null && _camera.orthographic)
            {
                _baseZoom = _camera.orthographicSize;
            }
        }
        
        private void Start()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            
            Debug.Log("[CameraJuice] ✅ Initialized - Butter Smooth Zoom Ready");
        }
        
        private void LateUpdate()
        {
            if (_camera == null || !_camera.orthographic) return;
            
            UpdateZoom();
        }
        
        // ====================================================================
        // ZOOM LOGIC
        // ====================================================================
        
        private void UpdateZoom()
        {
            // Calculate recover speed
            float speed = _recoverSpeedOverride > 0 ? _recoverSpeedOverride : _zoomRecoverSpeed;
            
            // Smoothly move current offset towards target (usually 0)
            _currentZoomOffset = Mathf.SmoothDamp(
                _currentZoomOffset,
                _targetZoomOffset,
                ref _zoomVelocity,
                1f / speed
            );
            
            // Target returns to 0 over time
            _targetZoomOffset = Mathf.Lerp(_targetZoomOffset, 0f, Time.deltaTime * speed * 0.5f);
            
            // Reset speed override
            if (Mathf.Abs(_currentZoomOffset) < 0.01f)
            {
                _recoverSpeedOverride = -1f;
            }
            
            // Apply zoom with danger offset
            float totalOffset = _currentZoomOffset + _dangerZoomOffset;
            totalOffset = Mathf.Clamp(totalOffset, -_maxZoomDelta, _maxZoomDelta);
            
            _camera.orthographicSize = _baseZoom + totalOffset;
        }
        
        // ====================================================================
        // PUBLIC API
        // ====================================================================
        
        /// <summary>
        /// Apply a zoom punch effect
        /// Positive = zoom in, Negative = zoom out
        /// </summary>
        public void ZoomPunch(float amount, float recoverSpeed = -1f)
        {
            // Clamp amount
            amount = Mathf.Clamp(amount, -_maxZoomDelta, _maxZoomDelta);
            
            // Add to current offset for stacking effect
            _targetZoomOffset = Mathf.Clamp(
                _targetZoomOffset + amount,
                -_maxZoomDelta,
                _maxZoomDelta
            );
            
            // Set custom recover speed if provided
            if (recoverSpeed > 0)
            {
                _recoverSpeedOverride = recoverSpeed;
            }
        }
        
        /// <summary>
        /// Set a persistent danger zoom offset
        /// </summary>
        public void SetDangerZoom(float offset)
        {
            _dangerZoomOffset = Mathf.Lerp(_dangerZoomOffset, offset, Time.deltaTime * 3f);
        }
        
        /// <summary>
        /// Set the base zoom level
        /// </summary>
        public void SetBaseZoom(float zoom)
        {
            _baseZoom = zoom;
        }
        
        /// <summary>
        /// Get current actual zoom
        /// </summary>
        public float GetCurrentZoom()
        {
            return _camera != null ? _camera.orthographicSize : _baseZoom;
        }
        
        /// <summary>
        /// Reset all zoom effects
        /// </summary>
        public void Reset()
        {
            _currentZoomOffset = 0f;
            _targetZoomOffset = 0f;
            _dangerZoomOffset = 0f;
            _zoomVelocity = 0f;
            _recoverSpeedOverride = -1f;
            
            if (_camera != null)
            {
                _camera.orthographicSize = _baseZoom;
            }
        }
    }
}