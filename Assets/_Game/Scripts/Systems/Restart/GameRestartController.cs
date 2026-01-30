// ═══════════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — GAME RESTART CONTROLLER (NAMESPACE'SİZ)
// ═══════════════════════════════════════════════════════════════════════════════

using UnityEngine;
using System.Collections;
using SparkShot.Core;  // Sadece EventBus için

public class GameRestartController : MonoBehaviour
{
    private static GameRestartController _instance;
    public static GameRestartController Instance => _instance;
    
    [Header("QUICK RESTART SETTINGS")]
    [SerializeField] [Range(0f, 0.5f)] private float restartDelay = 0.1f;
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [SerializeField] private bool tapToRestart = true;
    
    [Header("REFERENCES")]
    [SerializeField] private Transform spark;
    [SerializeField] private Transform theVoid;
    [SerializeField] private Transform startPlanet;
    
    private bool _isRestarting;
    
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        
        FindReferences();
    }
    
    private void OnEnable()
    {
        EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
    }
    
    private void OnDisable()
    {
        EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
    }
    
    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.GameOver)
        {
            ListenForQuickRestart();
        }
    }
    
    private void FindReferences()
    {
        if (spark == null)
        {
            GameObject sparkObj = GameObject.FindGameObjectWithTag("Player");
            if (sparkObj != null) spark = sparkObj.transform;
        }
        
        if (theVoid == null)
        {
            GameObject voidObj = GameObject.FindGameObjectWithTag("Void");
            if (voidObj != null) theVoid = voidObj.transform;
        }
        
        if (startPlanet == null)
        {
            GameObject startObj = GameObject.FindGameObjectWithTag("StartPlanet");
            if (startObj != null) startPlanet = startObj.transform;
        }
    }
    
    private void OnGameStateChanged(GameStateChangedEvent e)
    {
        // State değişikliğini dinle
    }
    
    private void ListenForQuickRestart()
    {
        if (_isRestarting) return;
        
        bool shouldRestart = false;
        
        if (Input.GetKeyDown(restartKey))
            shouldRestart = true;
        
        if (tapToRestart && Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began && !IsPointerOverUI())
                shouldRestart = true;
        }
        
#if UNITY_EDITOR || UNITY_STANDALONE
        if (tapToRestart && Input.GetMouseButtonDown(0) && !IsPointerOverUI())
            shouldRestart = true;
#endif
        
        if (shouldRestart)
            RequestRestart(true);
    }
    
    private bool IsPointerOverUI()
    {
        if (UnityEngine.EventSystems.EventSystem.current == null) return false;
        return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }
    
    public void RequestRestart(bool isQuickRestart = false)
    {
        if (_isRestarting) return;
        StartCoroutine(PerformRestart());
    }
    
    private IEnumerator PerformRestart()
    {
        _isRestarting = true;
        Time.timeScale = 1f;
        
        if (restartDelay > 0)
            yield return new WaitForSeconds(restartDelay);
        
        // Spark'ı resetle
        if (spark != null && startPlanet != null)
        {
            spark.position = startPlanet.position + Vector3.up * 1.5f;
            
            Rigidbody2D rb = spark.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            
            TrailRenderer trail = spark.GetComponent<TrailRenderer>();
            if (trail != null) trail.Clear();
        }
        
        // Void'u resetle
        if (theVoid != null)
        {
            theVoid.position = new Vector3(theVoid.position.x, -15f, theVoid.position.z);
        }
        
        // GameManager'a restart yaptır
        if (GameManager.Instance != null)
            GameManager.Instance.RestartGame();
        
        Debug.Log("[GameRestartController] Restart tamamlandı");
        _isRestarting = false;
    }
    
    public bool IsRestarting => _isRestarting;
}