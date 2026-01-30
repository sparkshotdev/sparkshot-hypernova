// Assets/_Game/Scripts/Gameplay/Loot/Loot.cs
using UnityEngine;
using SparkShot.Core;

namespace SparkShot.Gameplay
{
    public class Loot : MonoBehaviour
    {
        [Header("=== LOOT AYARLARI ===")]
        [SerializeField] private LootType _lootType = LootType.StarDust;
        [SerializeField] private int _amount = 1;
        
        [Header("=== GÖRSEL ===")]
        [SerializeField] private float _bobSpeed = 2f;
        [SerializeField] private float _bobAmount = 0.2f;
        [SerializeField] private float _rotateSpeed = 50f;

        private Vector3 _startPosition;
        private Renderer _renderer;

        public LootType LootType => _lootType;
        public int Amount => _amount;

        private void Start()
        {
            _startPosition = transform.position;
            _renderer = GetComponent<Renderer>();
        }

        private void Update()
        {
            // Yukarı aşağı sallanma
            float newY = _startPosition.y + Mathf.Sin(Time.time * _bobSpeed) * _bobAmount;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
            
            // Dönme
            transform.Rotate(0, 0, _rotateSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                Collect();
            }
        }

        public void Collect()
        {
            EventBus.Publish(new LootCollectedEvent(_lootType, _amount, transform.position));
            Destroy(gameObject);
        }

        public void Initialize(LootType type, int amount)
        {
            _lootType = type;
            _amount = amount;
            
            if (_renderer != null)
            {
                _renderer.material.color = GetColorForType(type);
            }
        }

        private Color GetColorForType(LootType type)
        {
            return type switch
            {
                LootType.StarDust => new Color(1f, 0.9f, 0.3f),
                LootType.EnergyOrb => new Color(0f, 1f, 1f),
                LootType.RareGem => new Color(1f, 0f, 1f),
                LootType.NebulaShard => new Color(0.5f, 0f, 1f),
                LootType.VoidEssence => new Color(0.8f, 0f, 0.3f),
                _ => Color.white
            };
        }
    }
}