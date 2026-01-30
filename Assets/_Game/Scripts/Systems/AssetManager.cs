using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class AssetManager : Singleton<AssetManager>
    {
        [Header("=== 3D PREFABS ===")]
        [SerializeField] private GameObject _sparkPrefab;
        [SerializeField] private GameObject _planetPrefab;
        [SerializeField] private GameObject _lumaPrefab;
        [SerializeField] private GameObject _bouncerPrefab;

        [Header("=== VFX PREFABS ===")]
        [SerializeField] private GameObject _launchVFX;
        [SerializeField] private GameObject _orbitVFX;
        [SerializeField] private GameObject _impactVFX;
        [SerializeField] private GameObject _collectVFX;

        [Header("=== 2D BACKGROUNDS ===")]
        [SerializeField] private Sprite[] _backgroundLayers;
        [SerializeField] private Material _backgroundMaterial;

        public GameObject SparkPrefab => _sparkPrefab;
        public GameObject PlanetPrefab => _planetPrefab;
        public GameObject LumaPrefab => _lumaPrefab;
        public GameObject BouncerPrefab => _bouncerPrefab;

        protected override void OnSingletonAwake()
        {
            Debug.Log("[AssetManager] Initialized");
        }

        public static Color GetPlanetColor(PlanetType type)
        {
            return type switch
            {
                PlanetType.Normal => new Color(0.3f, 0.8f, 1f),
                PlanetType.Bouncer => new Color(1f, 0.9f, 0.2f),
                PlanetType.Void => new Color(0.8f, 0.2f, 0.3f),
                PlanetType.Ice => new Color(0.7f, 0.95f, 1f),
                PlanetType.Lava => new Color(1f, 0.4f, 0.1f),
                PlanetType.BlackHole => new Color(0.1f, 0.05f, 0.2f),
                PlanetType.Moving => new Color(0.5f, 0.8f, 0.5f),
                PlanetType.Crumbling => new Color(0.6f, 0.4f, 0.2f),
                _ => Color.white
            };
        }

        public GameObject SpawnVFX(string type, Vector3 position)
        {
            GameObject prefab = type switch
            {
                "launch" => _launchVFX,
                "orbit" => _orbitVFX,
                "impact" => _impactVFX,
                "collect" => _collectVFX,
                _ => null
            };

            if (prefab != null)
            {
                return Instantiate(prefab, position, Quaternion.identity);
            }
            return null;
        }
    }
}