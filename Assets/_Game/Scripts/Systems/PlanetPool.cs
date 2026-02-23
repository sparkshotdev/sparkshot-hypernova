// ═══════════════════════════════════════════════════════════════════════════
// DOSYA: Assets/_Game/Scripts/Systems/PlanetPool.cs
// PROJE: SparkShot: Hypernova
// VERSİYON: 1.0 — GDD Bölüm 4.2.2 Uyumlu
// AÇIKLAMA: Generic Object Pool + Planet-özel spawn yöneticisi.
//           Destroy() çağrısını tamamen elimine eder → sıfır GC spike.
//           FlowLevelGenerator bu sistemi kullanır.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    // ───────────────────────────────────────────────────────────────────────
    // GENERIC OBJECT POOL
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Tip-güvenli, generic object pool.
    /// T: Component türevi herhangi bir MonoBehaviour.
    /// </summary>
    public class ObjectPool<T> where T : MonoBehaviour
    {
        private readonly T       _prefab;
        private readonly Transform _parent;
        private readonly Queue<T>  _idle  = new Queue<T>();
        private readonly List<T>   _active = new List<T>();

        public int ActiveCount => _active.Count;
        public int IdleCount   => _idle.Count;
        public int TotalCount  => _active.Count + _idle.Count;

        // ── Constructor ────────────────────────────────────────────────────

        public ObjectPool(T prefab, int initialSize, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;

            for (int i = 0; i < initialSize; i++)
                CreateNew();
        }

        // ── Public API ──────────────────────────────────────────────────────

        /// <summary>
        /// Havuzdan bir nesne al ve belirtilen pozisyona yerleştir.
        /// Havuz boşsa otomatik büyür.
        /// </summary>
        public T Rent(Vector2 position, Quaternion rotation = default)
        {
            T obj;

            if (_idle.Count > 0)
                obj = _idle.Dequeue();
            else
                obj = CreateNew();    // Auto-grow: havuz boşsa yeni oluştur

            obj.transform.position = position;
            obj.transform.rotation = rotation == default ? Quaternion.identity : rotation;
            obj.transform.localScale = Vector3.one;
            obj.gameObject.SetActive(true);

            _active.Add(obj);
            return obj;
        }

        /// <summary>
        /// Nesneyi havuza iade et. Pozisyonu sıfırlanır, deaktif edilir.
        /// </summary>
        public void Return(T obj)
        {
            if (obj == null) return;

            _active.Remove(obj);
            obj.gameObject.SetActive(false);
            obj.transform.position = Vector3.zero;
            _idle.Enqueue(obj);
        }

        /// <summary>
        /// Tüm aktif nesneleri havuza iade et.
        /// </summary>
        public void ReturnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                T obj = _active[i];
                if (obj == null) continue;
                obj.gameObject.SetActive(false);
                obj.transform.position = Vector3.zero;
                _idle.Enqueue(obj);
            }
            _active.Clear();
        }

        /// <summary>
        /// Threshold'un altındaki nesneleri havuzdan gerçekten sil (memory trim).
        /// Normal akışta gerek yok.
        /// </summary>
        public void Trim(int keepCount)
        {
            while (_idle.Count > keepCount)
            {
                T obj = _idle.Dequeue();
                if (obj != null) Object.Destroy(obj.gameObject);
            }
        }

        // ── Private ─────────────────────────────────────────────────────────

        private T CreateNew()
        {
            GameObject go = Object.Instantiate(_prefab.gameObject, Vector3.zero,
                                               Quaternion.identity, _parent);
            go.SetActive(false);
            return go.GetComponent<T>();
        }
    }

    // ───────────────────────────────────────────────────────────────────────
    // PLANET POOL MANAGER
    // ───────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Tüm gezegen prefablarını yönetir.
    ///
    /// KULLANIM:
    ///   // Gezegen spawn et
    ///   Planet p = PlanetPool.Instance.Spawn(PlanetType.Bouncer, pos);
    ///
    ///   // Gezegeni geri ver (Void yuttuğunda veya despawn mesafesinde)
    ///   PlanetPool.Instance.Despawn(p);
    ///
    /// FlowLevelGenerator bu API'yi kullanır — Destroy() çağrısı YOK.
    /// </summary>
    public class PlanetPool : Singleton<PlanetPool>
    {
        // ── PREFAB REFERANSLARI ─────────────────────────────────────────────

        [Header("=== PREFABLAR ===")]
        [Tooltip("PlanetType enum sıralamasına göre: Normal, Bouncer, Void, Ice, Lava, BlackHole, Moving, Crumbling")]
        [SerializeField] private Planet[] _planetPrefabs;   // 8 eleman (PlanetType enum = 8 değer)

        [Header("=== HAVUZ BOYUTLARI ===")]
        [SerializeField] private int _initialPoolSizePerType = 8;

        [Header("=== DEBUG ===")]
        [SerializeField] private bool _showPoolStats = false;

        // ── RUNTIME ────────────────────────────────────────────────────────

        private readonly Dictionary<PlanetType, ObjectPool<Planet>> _pools
            = new Dictionary<PlanetType, ObjectPool<Planet>>();

        // Hangi pool'a ait olduğunu takip et (O(1) Despawn)
        private readonly Dictionary<Planet, PlanetType> _activePlanetTypes
            = new Dictionary<Planet, PlanetType>();

        // ── LIFECYCLE ───────────────────────────────────────────────────────

        protected override void OnSingletonAwake()
        {
            ValidatePrefabs();
            BuildPools();
        }

        // ── PUBLIC API ──────────────────────────────────────────────────────

        /// <summary>
        /// Belirtilen tipte gezegen spawn et.
        /// Returns null if prefab missing.
        /// </summary>
        public Planet Spawn(PlanetType type, Vector2 position)
        {
            if (!_pools.TryGetValue(type, out var pool))
            {
                Debug.LogWarning($"[PlanetPool] Pool bulunamadı: {type}");
                return null;
            }

            Planet planet = pool.Rent(position);

            // Tipe göre gezegeni initialize et
            planet.Initialize(type);

            _activePlanetTypes[planet] = type;

            if (_showPoolStats)
                Debug.Log($"[PlanetPool] Spawn {type} @ {position} | Active: {pool.ActiveCount}");

            return planet;
        }

        /// <summary>
        /// Gezegeni pool'a iade et.
        /// Void yuttuğunda veya despawn mesafesine girdiğinde çağrılır.
        /// </summary>
        public void Despawn(Planet planet)
        {
            if (planet == null) return;

            if (!_activePlanetTypes.TryGetValue(planet, out PlanetType type))
            {
                // Bilinmeyen — sahne kurulumundan gelen sabit gezegen olabilir
                planet.gameObject.SetActive(false);
                return;
            }

            if (_pools.TryGetValue(type, out var pool))
                pool.Return(planet);

            _activePlanetTypes.Remove(planet);
        }

        /// <summary>
        /// Tüm aktif gezegenleri despawn et (restart / level change).
        /// </summary>
        public void DespawnAll()
        {
            foreach (var kv in _pools)
                kv.Value.ReturnAll();

            _activePlanetTypes.Clear();
        }

        /// <summary>
        /// Belirtilen Y koordinatının altındaki gezegenleri despawn et.
        /// FlowLevelGenerator'ın cleanup mantığında kullanılır.
        /// </summary>
        public void DespawnBelowY(float yThreshold)
        {
            // Snapshot al (despawn sırasında dictionary değişir)
            Planet[] snapshot = new Planet[_activePlanetTypes.Count];
            _activePlanetTypes.Keys.CopyTo(snapshot, 0);

            foreach (Planet p in snapshot)
            {
                if (p != null && p.transform.position.y < yThreshold)
                    Despawn(p);
            }
        }

        // ── STATS ────────────────────────────────────────────────────────────

        public int GetActiveCount(PlanetType type)
            => _pools.TryGetValue(type, out var pool) ? pool.ActiveCount : 0;

        public int GetTotalActiveCount()
        {
            int total = 0;
            foreach (var pool in _pools.Values) total += pool.ActiveCount;
            return total;
        }

        // ── SETUP ────────────────────────────────────────────────────────────

        private void ValidatePrefabs()
        {
            int enumCount = System.Enum.GetValues(typeof(PlanetType)).Length;

            if (_planetPrefabs == null || _planetPrefabs.Length < enumCount)
            {
                Debug.LogError($"[PlanetPool] {enumCount} prefab bekleniyor " +
                               $"({_planetPrefabs?.Length ?? 0} atanmış). " +
                               "Inspector'da tüm PlanetType prefablarını atayın.");
            }
        }

        private void BuildPools()
        {
            var types = (PlanetType[])System.Enum.GetValues(typeof(PlanetType));
            Transform poolRoot = new GameObject("PlanetPoolRoot").transform;
            poolRoot.SetParent(transform);

            foreach (PlanetType type in types)
            {
                int index = (int)type;
                if (_planetPrefabs == null || index >= _planetPrefabs.Length
                    || _planetPrefabs[index] == null)
                {
                    Debug.LogWarning($"[PlanetPool] Prefab eksik: {type} (index {index})");
                    continue;
                }

                // Her tip için ayrı parent
                Transform typeRoot = new GameObject($"Pool_{type}").transform;
                typeRoot.SetParent(poolRoot);

                var pool = new ObjectPool<Planet>(
                    _planetPrefabs[index],
                    _initialPoolSizePerType,
                    typeRoot
                );

                _pools[type] = pool;
            }

            Debug.Log($"[PlanetPool] {_pools.Count} pool oluşturuldu " +
                      $"(her biri {_initialPoolSizePerType} başlangıç nesnesi)");
        }

        // ── DEBUG ────────────────────────────────────────────────────────────

#if UNITY_EDITOR
        private void OnGUI()
        {
            if (!_showPoolStats) return;

            GUILayout.BeginArea(new Rect(10, 200, 200, 300));
            GUILayout.Label("=== Planet Pool ===");
            foreach (var kv in _pools)
            {
                GUILayout.Label($"{kv.Key}: {kv.Value.ActiveCount}/{kv.Value.TotalCount}");
            }
            GUILayout.EndArea();
        }
#endif
    }
}
