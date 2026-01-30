using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Systems
{
    [System.Serializable]
    public class SoundEffect
    {
        public string Name;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        [Range(0.5f, 2f)] public float PitchMin = 0.9f;
        [Range(0.5f, 2f)] public float PitchMax = 1.1f;
    }

    public class AudioManager : Singleton<AudioManager>
    {
        [Header("=== SES KAYNAKLARI ===")]
        [SerializeField] private AudioSource _sfxSource;
        [SerializeField] private AudioSource _musicSource;

        [Header("=== SES EFEKTLERİ ===")]
        [SerializeField] private AudioClip _launchClip;
        [SerializeField] private AudioClip _orbitEnterClip;
        [SerializeField] private AudioClip _ricochetClip;
        [SerializeField] private AudioClip _bounceClip;
        [SerializeField] private AudioClip _lootCollectClip;
        [SerializeField] private AudioClip _deathClip;

        [Header("=== MÜZİK ===")]
        [SerializeField] private AudioClip _backgroundMusic;
        [SerializeField] [Range(0f, 1f)] private float _musicVolume = 0.3f;

        [Header("=== AYARLAR ===")]
        [SerializeField] [Range(0f, 1f)] private float _sfxVolume = 1f;
        [SerializeField] private bool _sfxEnabled = true;
        [SerializeField] private bool _musicEnabled = true;

        protected override void OnSingletonAwake()
        {
            SetupAudioSources();
            SubscribeEvents();
        }

        private void SetupAudioSources()
        {
            if (_sfxSource == null)
            {
                GameObject sfxObj = new GameObject("SFX_Source");
                sfxObj.transform.SetParent(transform);
                _sfxSource = sfxObj.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
            }

            if (_musicSource == null)
            {
                GameObject musicObj = new GameObject("Music_Source");
                musicObj.transform.SetParent(transform);
                _musicSource = musicObj.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
            }
        }

        private void Start()
        {
            if (_backgroundMusic != null && _musicEnabled)
            {
                PlayBackgroundMusic();
            }
        }

        private void SubscribeEvents()
        {
            EventBus.Subscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Subscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        protected override void OnDestroy()
        {
            EventBus.Unsubscribe<SparkLaunchedEvent>(OnSparkLaunched);
            EventBus.Unsubscribe<SparkOrbitEnteredEvent>(OnOrbitEntered);
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<LootCollectedEvent>(OnLootCollected);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            base.OnDestroy();
        }

        public void PlaySound(AudioClip clip, float volumeMultiplier = 1f, float pitch = 1f)
        {
            if (!_sfxEnabled || clip == null || _sfxSource == null) return;

            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, _sfxVolume * volumeMultiplier);
        }

        public void PlayBackgroundMusic()
        {
            if (!_musicEnabled || _backgroundMusic == null || _musicSource == null) return;

            _musicSource.clip = _backgroundMusic;
            _musicSource.volume = _musicVolume;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource != null)
            {
                _musicSource.Stop();
            }
        }

        public void SetSFXVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
        }

        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume;
            }
        }

        public void ToggleSFX(bool enabled)
        {
            _sfxEnabled = enabled;
        }

        public void ToggleMusic(bool enabled)
        {
            _musicEnabled = enabled;
            if (enabled)
                PlayBackgroundMusic();
            else
                StopMusic();
        }

        private void OnSparkLaunched(SparkLaunchedEvent e)
        {
            PlaySound(_launchClip, 0.8f, Random.Range(0.95f, 1.05f));
        }

        private void OnOrbitEntered(SparkOrbitEnteredEvent e)
        {
            PlaySound(_orbitEnterClip, 0.6f, Random.Range(0.9f, 1.1f));
        }

        private void OnRicochet(RicochetTriggeredEvent e)
        {
            float pitch = 1f + (e.ComboCount * 0.1f);
            pitch = Mathf.Clamp(pitch, 0.8f, 2f);
            PlaySound(_ricochetClip, 1f, pitch);
        }

        private void OnLootCollected(LootCollectedEvent e)
        {
            // ✅ DÜZELTILDI: Enum switch kullanımı
            float pitch = e.LootType switch
            {
                LootType.VoidEssence => 1.3f,
                LootType.NebulaShard => 1.15f,
                _ => 1f
            };
            PlaySound(_lootCollectClip, 0.7f, pitch);
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            PlaySound(_deathClip, 1f, 0.8f);
        }
    }
}