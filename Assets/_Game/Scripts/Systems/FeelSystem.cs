// ============================================================================
// SPARKSHOT: HYPERNOVA - FEEL SYSTEM
// Celâleddin Paşa V6.0 - Production Ready
// Game Juice: Flash, Combo, Audio (NO SHAKE)
// ============================================================================

using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class FeelSystem : Singleton<FeelSystem>
    {
        // ====================================================================
        // SCREEN FLASH
        // ====================================================================
        
        [Header("=== SCREEN FLASH ===")]
        [SerializeField] private SpriteRenderer _flashOverlay;
        [SerializeField] private float _flashFadeDuration = 0.15f;
        
        private Color _flashColor;
        private float _flashTimer;
        
        // ====================================================================
        // COMBO SYSTEM
        // ====================================================================
        
        [Header("=== COMBO ===")]
        [SerializeField] private float _comboTimeWindow = 2f;
        
        private int _currentCombo;
        private float _comboTimer;
        
        public int CurrentCombo => _currentCombo;
        
        // ====================================================================
        // AUDIO
        // ====================================================================
        
        [Header("=== AUDIO ===")]
        [SerializeField] private AudioClip _launchSound;
        [SerializeField] private AudioClip _bounceSound;
        [SerializeField] private AudioClip _comboSound;
        
        private AudioSource _audioSource;
        
        // ====================================================================
        // UNITY LIFECYCLE
        // ====================================================================
        
        protected override void OnSingletonAwake()
        {
            SetupAudio();
            SetupFlashOverlay();
            SubscribeToEvents();
            
            Debug.Log("[Feel] ✅ FeelSystem initialized (No Shake Mode)");
        }
        
        protected override void OnDestroy()
        {
            base.OnDestroy();
            UnsubscribeFromEvents();
        }
        
        private void Update()
        {
            UpdateFlash();
            UpdateCombo();
        }
        
        // ====================================================================
        // SETUP
        // ====================================================================
        
        private void SetupAudio()
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
        }
        
        private void SetupFlashOverlay()
        {
            if (_flashOverlay == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    GameObject flashObj = new GameObject("FlashOverlay");
                    flashObj.transform.SetParent(mainCam.transform);
                    flashObj.transform.localPosition = new Vector3(0, 0, 5);
                    
                    _flashOverlay = flashObj.AddComponent<SpriteRenderer>();
                    _flashOverlay.sprite = CreateWhiteSprite();
                    _flashOverlay.sortingOrder = 9999;
                    _flashOverlay.color = Color.clear;
                    flashObj.transform.localScale = new Vector3(100, 100, 1);
                }
            }
        }
        
        private Sprite CreateWhiteSprite()
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.one * 0.5f);
        }
        
        private void SubscribeToEvents()
        {
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }
        
        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }
        
        // ====================================================================
        // SCREEN FLASH
        // ====================================================================
        
        public void Flash(Color color, float alpha = 0.3f)
        {
            if (_flashOverlay == null) return;
            
            color.a = alpha;
            _flashColor = color;
            _flashTimer = _flashFadeDuration;
            _flashOverlay.color = _flashColor;
        }
        
        private void UpdateFlash()
        {
            if (_flashOverlay == null) return;
            
            if (_flashTimer > 0)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                float t = _flashTimer / _flashFadeDuration;
                Color c = _flashColor;
                c.a = _flashColor.a * t;
                _flashOverlay.color = c;
            }
            else
            {
                _flashOverlay.color = Color.clear;
            }
        }
        
        // ====================================================================
        // COMBO SYSTEM
        // ====================================================================
        
        public void AddCombo()
        {
            _currentCombo++;
            _comboTimer = _comboTimeWindow;
            
            // Flash effect for high combos
            if (_currentCombo >= 3)
            {
                Flash(Color.yellow, 0.15f + _currentCombo * 0.03f);
            }
            
            // Play combo sound with increasing pitch
            PlaySoundWithPitch(_comboSound, 0.9f + _currentCombo * 0.1f);
            
            Debug.Log($"[Feel] COMBO: {_currentCombo}x");
        }
        
        public void ResetCombo()
        {
            if (_currentCombo > 0)
            {
                Debug.Log($"[Feel] Combo ended: {_currentCombo}x");
            }
            _currentCombo = 0;
        }
        
        private void UpdateCombo()
        {
            if (_currentCombo > 0)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0)
                {
                    ResetCombo();
                }
            }
        }
        
        // ====================================================================
        // AUDIO
        // ====================================================================
        
        public void PlaySound(AudioClip clip, float volume = 1f)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.PlayOneShot(clip, volume);
        }
        
        public void PlaySoundWithPitch(AudioClip clip, float pitch, float volume = 1f)
        {
            if (clip == null || _audioSource == null) return;
            _audioSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            _audioSource.PlayOneShot(clip, volume);
            _audioSource.pitch = 1f;
        }
        
        // ====================================================================
        // EVENT HANDLERS
        // ====================================================================
        
        private void OnSparkLaunched(SparkLaunchedEvent e)
        {
            PlaySound(_launchSound, 0.8f);
            
            if (e.WasRicochet)
            {
                AddCombo();
            }
        }
        
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            Flash(Color.yellow, 0.2f);
            PlaySoundWithPitch(_bounceSound, 0.9f + e.ComboCount * 0.1f);
            AddCombo();
        }
        
        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            // Refresh combo timer when landing
            if (_currentCombo > 0)
            {
                _comboTimer = _comboTimeWindow;
            }
        }
        
        private void OnPlayerDied(PlayerDiedEvent e)
        {
            Flash(Color.red, 0.4f);
            ResetCombo();
        }
        
        // ====================================================================
        // PUBLIC API
        // ====================================================================
        
        /// <summary>
        /// Celebrate a milestone achievement
        /// </summary>
        public void CelebrateMilestone()
        {
            Flash(Color.green, 0.3f);
            Debug.Log("[Feel] 🎉 Milestone celebrated!");
        }
    }
}