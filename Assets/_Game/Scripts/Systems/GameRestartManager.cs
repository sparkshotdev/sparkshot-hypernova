using UnityEngine;
using UnityEngine.SceneManagement;
using SparkShot.Core;

namespace SparkShot.Systems
{
    public class GameRestartManager : MonoBehaviour
    {
        public static GameRestartManager Instance { get; private set; }

        private bool _isDead = false;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            Debug.Log("[Restart] ✅ Initialized");
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnPlayerDied(PlayerDiedEvent e)
        {
            if (_isDead) return; // Çift ölümü engelle
            _isDead = true;

            Debug.Log($"[Restart] 💀 Player öldü: {e.Cause}");

            // GameState'i değiştir
            if (GameManager.HasInstance)
            {
                GameManager.Instance.SetState(GameState.GameOver);
            }
        }

        /// <summary>
        /// Sahneyi yeniden yükler
        /// </summary>
        public void QuickRestart()
        {
            Debug.Log("[Restart] 🔄 Sahne yeniden yükleniyor...");
            Time.timeScale = 1f;
            _isDead = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>
        /// Ana menüye döner (şimdilik sahneyi yeniden yükler)
        /// </summary>
        public void ReturnToMainMenu()
        {
            Debug.Log("[Restart] 🏠 Ana menüye dönülüyor...");
            Time.timeScale = 1f;
            _isDead = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}