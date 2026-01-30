// Assets/_Game/Scripts/Systems/GameBootstrapper.cs
// VERSİYON: 2.0 (Sıralama Düzeltmesi)

using UnityEngine;
using SparkShot.Core;
using SparkShot.Gameplay;
using System.Collections;

namespace SparkShot.Systems
{
    /// <summary>
    /// GAME BOOTSTRAPPER v2.0
    /// - Doğru sıralama: Önce Generator, Sonra Spark
    /// - Spark'ı start planet'e yerleştir
    /// - Coroutine ile bekle
    /// </summary>
    public class GameBootstrapper : MonoBehaviour
    {
        [Header("=== REFERANSLAR ===")]
        [SerializeField] private SparkController _spark;
        [SerializeField] private TheVoid _theVoid;
        
        [Header("=== AYARLAR ===")]
        [SerializeField] private bool _autoStartGame = false;
        [SerializeField] private float _initDelay = 0.1f; // Generator'ın bitmesini bekle
        [SerializeField] private bool _showDebugLogs = true;

        private bool _isInitialized = false;

        private void Start()
        {
            // Referansları bul
            if (_spark == null)
                _spark = FindFirstObjectByType<SparkController>();
            
            if (_theVoid == null)
                _theVoid = FindFirstObjectByType<TheVoid>();

            // Event'lere abone ol
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);

            // Sadece autoStart true ise hemen başlat (test için)
            if (_autoStartGame)
            {
                StartCoroutine(DelayedInitialize());
            }
            else
            {
                // MainMenu'de bekle
                PrepareForMainMenu();
            }

            if (_showDebugLogs)
                Debug.Log("[Bootstrapper] ✅ Ready - Waiting for Play...");
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Playing && !_isInitialized)
            {
                // Coroutine ile bekleyerek başlat
                StartCoroutine(DelayedInitialize());
            }
            else if (e.NewState == GameState.MainMenu)
            {
                _isInitialized = false;
                PrepareForMainMenu();
            }
        }

        /// <summary>
        /// MainMenu için hazırlık - Spark ve Void pasif
        /// </summary>
        private void PrepareForMainMenu()
        {
            if (_spark != null)
            {
                _spark.transform.position = new Vector3(0, -3, 0);
                var rb = _spark.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.bodyType = RigidbodyType2D.Kinematic;
                }
            }

            if (_theVoid != null)
            {
                _theVoid.ResetPosition(-20f);
            }

            if (_showDebugLogs)
                Debug.Log("[Bootstrapper] MainMenu hazır - Oyun beklemede");
        }

        /// <summary>
        /// Generator'ın bitmesini bekleyip sonra Spark'ı yerleştir
        /// </summary>
        private IEnumerator DelayedInitialize()
        {
            if (_isInitialized) yield break;

            if (_showDebugLogs)
                Debug.Log("[Bootstrapper] Initializing game (waiting for generator)...");

            // FlowLevelGenerator'ın level oluşturmasını bekle
            yield return new WaitForSeconds(_initDelay);

            // Şimdi FlowLevelGenerator hazır olmalı
            int maxAttempts = 10;
            int attempts = 0;
            GameObject startPlanet = null;

            while (startPlanet == null && attempts < maxAttempts)
            {
                startPlanet = GameObject.FindWithTag("StartPlanet");
                
                if (startPlanet == null)
                {
                    // Generator'dan manuel al
                    if (FlowLevelGenerator.Instance != null && !FlowLevelGenerator.Instance.IsInitialized)
                    {
                        // Generator henüz başlamadı, bir frame bekle
                        yield return null;
                    }
                    else
                    {
                        // Tag'siz gezegen ara
                        var planets = FindObjectsByType<Planet>(FindObjectsSortMode.None);
                        if (planets.Length > 0)
                        {
                            // En alttaki gezegeni bul
                            Planet lowestPlanet = null;
                            float lowestY = float.MaxValue;
                            
                            foreach (var p in planets)
                            {
                                if (p.transform.position.y < lowestY)
                                {
                                    lowestY = p.transform.position.y;
                                    lowestPlanet = p;
                                }
                            }
                            
                            if (lowestPlanet != null)
                            {
                                startPlanet = lowestPlanet.gameObject;
                                startPlanet.tag = "StartPlanet"; // Tag'i ayarla
                            }
                        }
                    }
                }
                
                attempts++;
                yield return new WaitForSeconds(0.05f);
            }

            _isInitialized = true;

            // Spark'ı yerleştir
            PlaceSparkOnPlanet(startPlanet);

            // Void'u resetle
            if (_theVoid != null)
            {
                _theVoid.ResetBelowPlayer(15f);
            }

            if (_showDebugLogs)
                Debug.Log("[Bootstrapper] ✅ Game initialized!");
        }

        private void PlaceSparkOnPlanet(GameObject planetObj)
        {
            if (_spark == null)
            {
                _spark = FindFirstObjectByType<SparkController>();
                if (_spark == null)
                {
                    Debug.LogError("[Bootstrapper] SparkController bulunamadı!");
                    return;
                }
            }

            if (planetObj != null)
            {
                Planet planet = planetObj.GetComponent<Planet>();
                if (planet != null)
                {
                    // Spark'ı gezegenin yörünge mesafesine yerleştir
                    Vector3 orbitPos = planetObj.transform.position + Vector3.up * planet.OrbitRadius;
                    _spark.transform.position = orbitPos;
                    
                    // Rigidbody ayarla
                    var rb = _spark.GetComponent<Rigidbody2D>();
                    if (rb != null)
                    {
                        rb.bodyType = RigidbodyType2D.Dynamic;
                        rb.linearVelocity = Vector2.zero;
                    }

                    // Yörüngeye sok
                    _spark.EnterOrbit(planetObj.transform, planet.OrbitRadius);

                    if (_showDebugLogs)
                        Debug.Log($"[Bootstrapper] ✅ Spark placed on {planetObj.name} at {orbitPos}");
                    
                    return;
                }
            }

            // Fallback: Varsayılan pozisyon + yukarı fırlat
            if (_showDebugLogs)
                Debug.LogWarning("[Bootstrapper] No planet found - using fallback");
            
            _spark.transform.position = new Vector3(0, 0, 0);
            var rbFallback = _spark.GetComponent<Rigidbody2D>();
            if (rbFallback != null)
            {
                rbFallback.bodyType = RigidbodyType2D.Dynamic;
                rbFallback.linearVelocity = Vector2.up * 8f;
            }
        }
    }
}