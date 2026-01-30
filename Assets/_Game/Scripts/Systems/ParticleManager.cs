// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/ParticleManager.cs
// PROJE: SparkShot: Hypernova
// AÇIKLAMA: Object Pooling ile VFX yönetimi
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using SparkShot.Juice;

namespace SparkShot.Systems
{
    /// <summary>
    /// Pool'lanacak VFX item tanımı
    /// </summary>
    [System.Serializable]
    public class VFXPoolItem
    {
        public VFXType type;
        public GameObject prefab;
        [Range(3, 30)] public int poolSize = 10;

        [HideInInspector] public Queue<ParticleSystem> pool;
    }

    /// <summary>
    /// Tüm particle efektlerini pool üzerinden yönetir.
    /// Asla Instantiate/Destroy döngüsü yapmaz.
    /// </summary>
    public class ParticleManager : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════════
        // SINGLETON
        // ═══════════════════════════════════════════════════════════════════

        public static ParticleManager Instance { get; private set; }

        // ═══════════════════════════════════════════════════════════════════
        // INSPECTOR AYARLARI
        // ═══════════════════════════════════════════════════════════════════

        [Header("=== VFX POOL AYARLARI ===")]
        [SerializeField] private List<VFXPoolItem> vfxItems = new List<VFXPoolItem>();

        [Header("=== AYARLAR ===")]
        [SerializeField] private Transform poolParent;

        // ═══════════════════════════════════════════════════════════════════
        // PRİVATE DEĞİŞKENLER
        // ═══════════════════════════════════════════════════════════════════

        private Dictionary<VFXType, VFXPoolItem> _vfxLookup;
        private bool _isInitialized = false;

        // ═══════════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        // ═══════════════════════════════════════════════════════════════════

        private void Awake()
        {
            // Singleton kontrolü
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializePools();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // POOL BAŞLATMA
        // ═══════════════════════════════════════════════════════════════════

        private void InitializePools()
        {
            if (_isInitialized) return;

            _vfxLookup = new Dictionary<VFXType, VFXPoolItem>();

            // Pool parent yoksa oluştur
            if (poolParent == null)
            {
                GameObject poolObj = new GameObject("_VFX_Pool");
                poolObj.transform.SetParent(transform);
                poolParent = poolObj.transform;
            }

            // Her VFX tipi için pool oluştur
            foreach (VFXPoolItem item in vfxItems)
            {
                if (item.prefab == null)
                {
                    Debug.LogWarning($"[ParticleManager] {item.type} prefab atanmamış!");
                    continue;
                }

                item.pool = new Queue<ParticleSystem>();

                // Pool'u önceden doldur
                for (int i = 0; i < item.poolSize; i++)
                {
                    ParticleSystem ps = CreateParticle(item);
                    item.pool.Enqueue(ps);
                }

                _vfxLookup.Add(item.type, item);
            }

            _isInitialized = true;
            Debug.Log($"[ParticleManager] {_vfxLookup.Count} VFX tipi hazır.");
        }

        private ParticleSystem CreateParticle(VFXPoolItem item)
        {
            GameObject obj = Instantiate(item.prefab, poolParent);
            obj.name = $"VFX_{item.type}";
            obj.SetActive(false);

            ParticleSystem ps = obj.GetComponent<ParticleSystem>();

            if (ps != null)
            {
                var main = ps.main;
                main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.Callback;
            }

            return ps;
        }

        // ═══════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>
        /// Belirtilen pozisyonda efekt oynat
        /// </summary>
        public void Play(VFXType type, Vector3 position)
        {
            Play(type, position, Quaternion.identity, 1f);
        }

        /// <summary>
        /// Belirtilen pozisyon ve rotasyonda efekt oynat
        /// </summary>
        public void Play(VFXType type, Vector3 position, Quaternion rotation)
        {
            Play(type, position, rotation, 1f);
        }

        /// <summary>
        /// Tam kontrollü efekt oynatma
        /// </summary>
        public void Play(VFXType type, Vector3 position, Quaternion rotation, float scale)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning("[ParticleManager] Henüz başlatılmadı!");
                return;
            }

            if (!_vfxLookup.TryGetValue(type, out VFXPoolItem item))
            {
                Debug.LogWarning($"[ParticleManager] {type} bulunamadı!");
                return;
            }

            ParticleSystem ps = GetFromPool(item);

            if (ps == null) return;

            // Transform ayarla
            ps.transform.SetParent(poolParent);
            ps.transform.position = position;
            ps.transform.rotation = rotation;
            ps.transform.localScale = Vector3.one * scale;

            // Oynat
            ps.gameObject.SetActive(true);
            ps.Clear();
            ps.Play();

            // Bitince pool'a geri dön
            StartCoroutine(ReturnToPoolWhenDone(ps, item));
        }

        /// <summary>
        /// Bir Transform'a bağlı efekt oynat (takip eder)
        /// </summary>
        public void PlayAttached(VFXType type, Transform parent, Vector3 localOffset)
        {
            if (!_isInitialized || !_vfxLookup.TryGetValue(type, out VFXPoolItem item))
            {
                return;
            }

            ParticleSystem ps = GetFromPool(item);

            if (ps == null) return;

            ps.transform.SetParent(parent);
            ps.transform.localPosition = localOffset;
            ps.transform.localRotation = Quaternion.identity;
            ps.transform.localScale = Vector3.one;

            ps.gameObject.SetActive(true);
            ps.Clear();
            ps.Play();

            StartCoroutine(ReturnToPoolWhenDone(ps, item, true));
        }

        // ═══════════════════════════════════════════════════════════════════
        // KOLAY ERİŞİM METODLARI
        // ═══════════════════════════════════════════════════════════════════

        public void PlayLaunchBurst(Vector3 position, Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Play(VFXType.LaunchBurst, position, Quaternion.Euler(0, 0, angle));
        }

        public void PlayImpact(Vector3 position, float intensity = 1f)
        {
            Play(VFXType.ImpactDust, position, Quaternion.identity, intensity);
        }

        public void PlayRicochet(Vector3 position, Vector2 normal)
        {
            float angle = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg;
            Play(VFXType.Ricochet, position, Quaternion.Euler(0, 0, angle));
        }

        public void PlayStarDustCollect(Vector3 position)
        {
            Play(VFXType.StarDustCollect, position);
        }

        public void PlayPerfectLaunch(Vector3 position, Vector2 direction)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Play(VFXType.PerfectLaunch, position, Quaternion.Euler(0, 0, angle), 1.5f);
        }

        public void PlayVoidDeath(Vector3 position)
        {
            Play(VFXType.VoidConsume, position, Quaternion.identity, 2f);
        }

        public void PlayComboMilestone(Vector3 position, int combo)
        {
            float scale = 1f + (combo / 25f);
            scale = Mathf.Clamp(scale, 1f, 3f);
            Play(VFXType.ComboMilestone, position, Quaternion.identity, scale);
        }

        // ═══════════════════════════════════════════════════════════════════
        // POOL YARDIMCI METODLARI
        // ═══════════════════════════════════════════════════════════════════

        private ParticleSystem GetFromPool(VFXPoolItem item)
        {
            if (item.pool.Count > 0)
            {
                return item.pool.Dequeue();
            }

            // Pool boş, yeni oluştur
            Debug.Log($"[ParticleManager] {item.type} pool genişliyor...");
            return CreateParticle(item);
        }

        private IEnumerator ReturnToPoolWhenDone(ParticleSystem ps, VFXPoolItem item, bool wasAttached = false)
        {
            // Particle bitene kadar bekle
            while (ps != null && ps.isPlaying)
            {
                yield return null;
            }

            if (ps == null) yield break;

            // Temizle
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.gameObject.SetActive(false);

            // Parent'ı geri al
            if (wasAttached)
            {
                ps.transform.SetParent(poolParent);
            }

            // Pool'a geri ver
            item.pool.Enqueue(ps);
        }
    }
}