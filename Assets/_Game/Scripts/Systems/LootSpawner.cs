using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;

namespace SparkShot.Systems
{
    public class LootSpawner : MonoBehaviour
    {
        [Header("=== SPAWN AYARLARI ===")]
        [SerializeField] private float _spawnChance = 0.4f;
        [SerializeField] private float _minSpawnDistance = 3f;
        [SerializeField] private float _maxSpawnDistance = 6f;
        [SerializeField] private float _horizontalRange = 3f;

        [Header("=== LOOT OLASILIKLARI ===")]
        [SerializeField] [Range(0, 100)] private int _starDustWeight = 70;
        [SerializeField] [Range(0, 100)] private int _nebulaShardWeight = 25;
        [SerializeField] [Range(0, 100)] private int _voidEssenceWeight = 5;

        [Header("=== DEĞERLER ===")]
        [SerializeField] private int _starDustValue = 10;
        [SerializeField] private int _nebulaShardValue = 50;
        [SerializeField] private int _voidEssenceValue = 200;

        private float _lastSpawnY;
        private Transform _player;

        private void Start()
        {
            var spark = FindFirstObjectByType<SparkController>();
            if (spark != null)
            {
                _player = spark.transform;
                _lastSpawnY = _player.position.y;
            }

            EventBus.Subscribe<SparkOrbitExitedEvent>(OnOrbitExited);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<SparkOrbitExitedEvent>(OnOrbitExited);
        }

        private void Update()
        {
            if (_player == null) return;

            float currentY = _player.position.y;
            float traveledDistance = currentY - _lastSpawnY;

            if (traveledDistance >= _minSpawnDistance)
            {
                if (Random.value < _spawnChance)
                {
                    SpawnLootNearPlayer();
                }
                _lastSpawnY = currentY;
            }
        }

        private void OnOrbitExited(SparkOrbitExitedEvent e)
        {
            // ✅ DÜZELTILDI: PlanetPosition kullan (Vector2)
            if (Random.value < _spawnChance * 0.5f)
            {
                // Planet object olduğu için position'a erişemiyoruz
                // Bunun yerine ExitVelocity'den spawn pozisyonu hesapla
                // veya player pozisyonunu kullan
                if (_player != null)
                {
                    Vector3 spawnPos = _player.position + new Vector3(
                        Random.Range(-2f, 2f),
                        Random.Range(1f, 3f),
                        0
                    );
                    SpawnLoot(spawnPos);
                }
            }
        }

        private void SpawnLootNearPlayer()
        {
            if (_player == null) return;

            Vector3 spawnPos = _player.position + new Vector3(
                Random.Range(-_horizontalRange, _horizontalRange),
                Random.Range(_minSpawnDistance, _maxSpawnDistance),
                0
            );

            SpawnLoot(spawnPos);
        }

        private void SpawnLoot(Vector3 position)
        {
            LootType type = SelectLootType();
            int value = GetLootValue(type);

            GameObject lootObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lootObj.name = $"Loot_{type}";
            lootObj.transform.position = position;
            lootObj.transform.localScale = Vector3.one * 0.5f;
            lootObj.transform.SetParent(transform);

            // 3D Collider kaldır, 2D ekle
            SphereCollider col3D = lootObj.GetComponent<SphereCollider>();
            if (col3D != null) DestroyImmediate(col3D);

            // 2D Collider ekle
            CircleCollider2D col2D = lootObj.AddComponent<CircleCollider2D>();
            col2D.isTrigger = true;
            col2D.radius = 0.3f;

            // Rigidbody2D ekle (trigger çalışması için)
            Rigidbody2D rb = lootObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic; // BU MODERN SİLAH

            // Loot component ekle
            Loot loot = lootObj.AddComponent<Loot>();
            loot.Initialize(type, value);
        }

        private LootType SelectLootType()
        {
            int total = _starDustWeight + _nebulaShardWeight + _voidEssenceWeight;
            int random = Random.Range(0, total);

            if (random < _starDustWeight)
                return LootType.StarDust;
            else if (random < _starDustWeight + _nebulaShardWeight)
                return LootType.NebulaShard;
            else
                return LootType.VoidEssence;
        }

        private int GetLootValue(LootType type)
        {
            return type switch
            {
                LootType.StarDust => _starDustValue,
                LootType.NebulaShard => _nebulaShardValue,
                LootType.VoidEssence => _voidEssenceValue,
                _ => _starDustValue
            };
        }
    }
}