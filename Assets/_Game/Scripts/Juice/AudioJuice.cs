// Assets/_Game/Scripts/Juice/AudioJuice.cs
using UnityEngine;

namespace SparkShot.Juice
{
    public class AudioJuice : MonoBehaviour
    {
        [Header("=== SES KAYNAKLARI ===")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource loopSource;
        
        [Header("=== SES KLİPLERİ ===")]
        [SerializeField] private AudioClip launchClip;
        [SerializeField] private AudioClip[] ricochetClips;
        [SerializeField] private AudioClip landingClip;
        [SerializeField] private AudioClip deathClip;
        [SerializeField] private AudioClip heartbeatClip;
        
        [Header("=== LOOT SESLERİ ===")]
        [SerializeField] private AudioClip coinClip;
        [SerializeField] private AudioClip energyClip;
        [SerializeField] private AudioClip rareClip;

        [Header("=== AYARLAR ===")]
        [SerializeField] private float pitchVariation = 0.1f;

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
            
            if (loopSource == null)
            {
                loopSource = gameObject.AddComponent<AudioSource>();
                loopSource.playOnAwake = false;
                loopSource.loop = true;
            }
        }

        public void PlayLaunch(float power)
        {
            if (launchClip == null) return;
            float pitch = Mathf.Lerp(1.2f, 0.8f, power);
            PlayWithVariation(launchClip, pitch);
        }

        public void PlayRicochet(int comboCount)
        {
            if (ricochetClips == null || ricochetClips.Length == 0) return;
            
            float pitch = Mathf.Clamp(0.9f + (comboCount * 0.1f), 0.9f, 1.5f);
            int clipIndex = Mathf.Min(comboCount - 1, ricochetClips.Length - 1);
            clipIndex = Mathf.Max(0, clipIndex);
            
            PlayWithVariation(ricochetClips[clipIndex], pitch);
        }

        public void PlayLanding()
        {
            if (landingClip == null) return;
            PlayWithVariation(landingClip, 1f);
        }

        public void PlayDeath()
        {
            if (deathClip == null) return;
            PlayWithVariation(deathClip, 0.8f, 1.2f);
        }

        public void PlayCoinCollect()
        {
            if (coinClip == null) return;
            PlayWithVariation(coinClip, Random.Range(1.0f, 1.3f), 0.6f);
        }

        public void PlayEnergyCollect()
        {
            if (energyClip == null) return;
            PlayWithVariation(energyClip, 1f, 0.8f);
        }

        public void PlayRareCollect()
        {
            if (rareClip == null) return;
            PlayWithVariation(rareClip, 1f, 1f);
        }

        private void PlayWithVariation(AudioClip clip, float basePitch, float volume = 1f)
        {
            sfxSource.pitch = basePitch + Random.Range(-pitchVariation, pitchVariation);
            sfxSource.PlayOneShot(clip, volume);
        }

        public void SetHeartbeatIntensity(float intensity)
        {
            if (heartbeatClip == null) return;

            if (intensity > 0.01f)
            {
                if (!loopSource.isPlaying)
                {
                    loopSource.clip = heartbeatClip;
                    loopSource.Play();
                }
                
                loopSource.pitch = Mathf.Lerp(0.8f, 1.5f, intensity);
                loopSource.volume = Mathf.Lerp(0.2f, 0.8f, intensity);
            }
            else
            {
                loopSource.Stop();
            }
        }
    }
}