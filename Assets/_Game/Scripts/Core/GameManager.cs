// Assets/_Game/Scripts/Core/GameManager.cs
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SparkShot.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver
    }

    public enum GameMode
    {
        Endless,
        Challenge,
        Tutorial,
        Infinity
    }

    public class GameManager : Singleton<GameManager>
    {
        [Header("=== AYARLAR ===")]
        [SerializeField] private GameState _initialState = GameState.MainMenu; // DEFAULT: MainMenu!
        [SerializeField] private bool _showDebugLogs = true;
        [SerializeField] private bool _useSceneReload = true;

        private GameState _currentState;
        private GameMode _currentMode = GameMode.Endless;

        private int _currentScore;
        private int _currentCombo;
        private int _ricochetCombo;
        private float _maxHeight;

        // === PROPERTIES ===
        public GameState CurrentState => _currentState;
        public GameMode CurrentMode => _currentMode;
        public bool IsPlaying => _currentState == GameState.Playing;
        public bool IsPaused => _currentState == GameState.Paused;
        public bool IsGameOver => _currentState == GameState.GameOver;
        public bool IsMainMenu => _currentState == GameState.MainMenu;
        
        public int CurrentScore => _currentScore;
        public int CurrentCombo => _currentCombo;
        public int RicochetCombo => _ricochetCombo;
        public float MaxHeight => _maxHeight;

        protected override void OnSingletonAwake()
        {
            // ÖNEMLİ: Her zaman MainMenu'de başla!
            _currentState = GameState.MainMenu;
            
            if (_showDebugLogs)
                Debug.Log($"[GameManager] Initialized - State: {_currentState}");
        }

        private void Start()
        {
            // UI'ın hazır olması için bir frame bekle, sonra state'i yayınla
            StartCoroutine(DelayedInitialStatePublish());
        }

        private System.Collections.IEnumerator DelayedInitialStatePublish()
        {
            yield return null; // Bir frame bekle
            
            // Eğer hala MainMenu'deyse UI'a bildir
            if (_currentState == GameState.MainMenu)
            {
                EventBus.Publish(new GameStateChangedEvent
                {
                    PreviousState = GameState.MainMenu,
                    NewState = GameState.MainMenu
                });
                
                if (_showDebugLogs)
                    Debug.Log("[GameManager] MainMenu state published to UI");
            }
        }

        public void SetState(GameState newState)
        {
            if (_currentState == newState) return;

            GameState previous = _currentState;
            _currentState = newState;

            if (_showDebugLogs)
                Debug.Log($"[GameManager] State: {previous} -> {newState}");

            EventBus.Publish(new GameStateChangedEvent
            {
                PreviousState = previous,
                NewState = newState
            });

            // Time Scale yönetimi
            if (newState == GameState.Paused)
                Time.timeScale = 0f;
            else
                Time.timeScale = 1f;
        }

        public void StartGame()
        {
            StartGame(_currentMode);
        }

        public void StartGame(GameMode mode)
        {
            _currentMode = mode;
            ResetStats();
            
            if (_showDebugLogs)
                Debug.Log($"[GameManager] Starting game - Mode: {mode}");
            
            SetState(GameState.Playing);
        }

        public void PauseGame()
        {
            if (_currentState == GameState.Playing)
                SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (_currentState == GameState.Paused)
                SetState(GameState.Playing);
        }

        public void EndGame()
        {
            if (_currentState != GameState.GameOver)
            {
                SaveHighScore();
                SetState(GameState.GameOver);
            }
        }

        public void RestartGame()
        {
            if (_showDebugLogs)
                Debug.Log("[GameManager] Restarting game...");

            Time.timeScale = 1f;
            ResetStats();

            if (_useSceneReload)
            {
                StartCoroutine(ReloadSceneAndStart());
            }
            else
            {
                SoftRestart();
            }
        }

        private System.Collections.IEnumerator ReloadSceneAndStart()
        {
            string currentScene = SceneManager.GetActiveScene().name;
            
            // Sahneyi yeniden yükle
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(currentScene);
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            yield return null; // Bir frame bekle
            
            // Yeni instance üzerinden oyunu başlat
            if (HasInstance)
            {
                Instance.StartGame(_currentMode);
            }
        }

        private void SoftRestart()
        {
            var spark = FindFirstObjectByType<Gameplay.SparkController>();
            if (spark != null)
            {
                spark.transform.position = Vector3.zero;
                var rb = spark.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                }
            }

            var theVoid = FindFirstObjectByType<Gameplay.TheVoid>();
            if (theVoid != null)
            {
                theVoid.ResetBelowPlayer(15f);
            }

            SetState(GameState.Playing);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            ResetStats();
            SetState(GameState.MainMenu);
        }

        public void AddScore(int amount)
        {
            _currentScore += amount;
        }

        public void SetCombo(int combo)
        {
            _currentCombo = combo;
        }

        public void SetRicochetCombo(int combo)
        {
            _ricochetCombo = combo;
        }

        public void SetMaxHeight(float height)
        {
            if (height > _maxHeight)
                _maxHeight = height;
        }

        private void ResetStats()
        {
            _currentScore = 0;
            _currentCombo = 0;
            _ricochetCombo = 0;
            _maxHeight = 0f;
        }

        private void SaveHighScore()
        {
            int saved = PlayerPrefs.GetInt("HighScore", 0);
            if (_currentScore > saved)
            {
                PlayerPrefs.SetInt("HighScore", _currentScore);
                PlayerPrefs.Save();
            }
        }

        public int GetHighScore()
        {
            return PlayerPrefs.GetInt("HighScore", 0);
        }
    }
}