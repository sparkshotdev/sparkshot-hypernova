// ============================================================================
// SPARKSHOT: HYPERNOVA - INPUT MANAGER
// Celâleddin Paşa V6.0 - Production Ready
// Handles Mouse & Touch Input for Aim and Launch
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;
using SparkShot.Core;

namespace SparkShot.Input
{
    public class InputManager : Singleton<InputManager>
    {
        // ====================================================================
        // INSPECTOR SETTINGS
        // ====================================================================
        
        [Header("=== AIM SETTINGS ===")]
        [Tooltip("Minimum drag distance to register aim")]
        [SerializeField] private float _deadzone = 0.05f;
        
        [Tooltip("Maximum drag distance for full power")]
        [SerializeField] private float _maxDragDistance = 3f;
        
        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showDebugLogs = false;
        
        // ====================================================================
        // PRIVATE FIELDS
        // ====================================================================
        
        private bool _isAiming = false;
        private Vector2 _aimStartScreenPos;
        private Vector2 _currentScreenPos;
        private Camera _mainCamera;
        
        // ====================================================================
        // PROPERTIES
        // ====================================================================
        
        public bool IsAiming => _isAiming;
        public Vector2 AimDirection { get; private set; }
        public float AimPower { get; private set; }
        
        // ====================================================================
        // EVENTS
        // ====================================================================
        
        public event System.Action OnAimStarted;
        public event System.Action<Vector2, float> OnAimUpdated;
        public event System.Action<Vector2, float> OnLaunched;
        public event System.Action OnAimCancelled;
        
        // ====================================================================
        // UNITY LIFECYCLE
        // ====================================================================
        
        protected override void OnSingletonAwake()
        {
            _mainCamera = Camera.main;
            
            if (_showDebugLogs)
            {
                Debug.Log("[Input] ✅ InputManager initialized");
            }
        }
        
        private void Update()
        {
            // Check if game is playing
            if (!GameManager.HasInstance) return;
            if (!GameManager.Instance.IsPlaying) return;
            
            // Handle input based on platform
            #if UNITY_EDITOR || UNITY_STANDALONE
            HandleMouseInput();
            #else
            HandleTouchInput();
            #endif
        }
        
        // ====================================================================
        // MOUSE INPUT (Desktop)
        // ====================================================================
        
        private void HandleMouseInput()
        {
            if (Mouse.current == null) return;
            
            Vector2 mousePosition = Mouse.current.position.ReadValue();
            
            // Left click pressed - Start aiming
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                StartAiming(mousePosition);
            }
            // Left click held - Update aiming
            else if (Mouse.current.leftButton.isPressed && _isAiming)
            {
                UpdateAiming(mousePosition);
            }
            // Left click released - Launch or cancel
            else if (Mouse.current.leftButton.wasReleasedThisFrame && _isAiming)
            {
                ReleaseAiming();
            }
            // Right click - Cancel aiming
            else if (Mouse.current.rightButton.wasPressedThisFrame && _isAiming)
            {
                CancelAiming();
            }
        }
        
        // ====================================================================
        // TOUCH INPUT (Mobile)
        // ====================================================================
        
        private void HandleTouchInput()
        {
            if (Touchscreen.current == null) return;
            
            var touches = Touchscreen.current.touches;
            if (touches.Count == 0) return;
            
            var primaryTouch = touches[0];
            Vector2 touchPosition = primaryTouch.position.ReadValue();
            
            switch (primaryTouch.phase.ReadValue())
            {
                case UnityEngine.InputSystem.TouchPhase.Began:
                    StartAiming(touchPosition);
                    break;
                    
                case UnityEngine.InputSystem.TouchPhase.Moved:
                case UnityEngine.InputSystem.TouchPhase.Stationary:
                    if (_isAiming)
                    {
                        UpdateAiming(touchPosition);
                    }
                    break;
                    
                case UnityEngine.InputSystem.TouchPhase.Ended:
                    if (_isAiming)
                    {
                        ReleaseAiming();
                    }
                    break;
                    
                case UnityEngine.InputSystem.TouchPhase.Canceled:
                    if (_isAiming)
                    {
                        CancelAiming();
                    }
                    break;
            }
        }
        
        // ====================================================================
        // AIM LOGIC
        // ====================================================================
        
        private void StartAiming(Vector2 screenPosition)
        {
            _isAiming = true;
            _aimStartScreenPos = screenPosition;
            _currentScreenPos = screenPosition;
            
            AimDirection = Vector2.zero;
            AimPower = 0f;
            
            if (_showDebugLogs)
            {
                Debug.Log($"[Input] Aim started at: {screenPosition}");
            }
            
            OnAimStarted?.Invoke();
        }
        
        private void UpdateAiming(Vector2 screenPosition)
        {
            _currentScreenPos = screenPosition;
            
            // Ensure we have a camera reference
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    Debug.LogError("[Input] No main camera found!");
                    return;
                }
            }
            
            // Convert screen positions to world positions
            Vector3 startWorld = _mainCamera.ScreenToWorldPoint(
                new Vector3(_aimStartScreenPos.x, _aimStartScreenPos.y, 10f)
            );
            Vector3 currentWorld = _mainCamera.ScreenToWorldPoint(
                new Vector3(_currentScreenPos.x, _currentScreenPos.y, 10f)
            );
            
            // Calculate drag vector (reversed for slingshot feel)
            Vector2 dragVector = new Vector2(
                startWorld.x - currentWorld.x,
                startWorld.y - currentWorld.y
            );
            
            float dragDistance = dragVector.magnitude;
            
            // Apply deadzone and calculate power
            if (dragDistance > _deadzone)
            {
                AimDirection = dragVector.normalized;
                AimPower = Mathf.Clamp01(dragDistance / _maxDragDistance);
            }
            else
            {
                AimDirection = Vector2.zero;
                AimPower = 0f;
            }
            
            OnAimUpdated?.Invoke(AimDirection, AimPower);
        }
        
        private void ReleaseAiming()
        {
            if (_showDebugLogs)
            {
                Debug.Log($"[Input] Released - Power: {AimPower:F3}, Dir: {AimDirection}");
            }
            
            // Check if power is sufficient for launch
            if (AimPower > 0.01f)
            {
                if (_showDebugLogs)
                {
                    Debug.Log("[Input] ✅ LAUNCH!");
                }
                OnLaunched?.Invoke(AimDirection, AimPower);
            }
            else
            {
                if (_showDebugLogs)
                {
                    Debug.Log("[Input] ❌ Cancelled (power too low)");
                }
                OnAimCancelled?.Invoke();
            }
            
            ResetAimState();
        }
        
        private void CancelAiming()
        {
            if (_showDebugLogs)
            {
                Debug.Log("[Input] Aim cancelled");
            }
            
            OnAimCancelled?.Invoke();
            ResetAimState();
        }
        
        private void ResetAimState()
        {
            _isAiming = false;
            AimDirection = Vector2.zero;
            AimPower = 0f;
        }
        
        // ====================================================================
        // PUBLIC API
        // ====================================================================
        
        /// <summary>
        /// Force cancel any active aiming
        /// </summary>
        public void ForceCancel()
        {
            if (_isAiming)
            {
                CancelAiming();
            }
        }
        
        /// <summary>
        /// Set the deadzone threshold
        /// </summary>
        public void SetDeadzone(float deadzone)
        {
            _deadzone = Mathf.Max(0.01f, deadzone);
        }
        
        /// <summary>
        /// Set the maximum drag distance
        /// </summary>
        public void SetMaxDragDistance(float distance)
        {
            _maxDragDistance = Mathf.Max(0.5f, distance);
        }
    }
}