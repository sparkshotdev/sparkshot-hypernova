// ═══════════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — FLOATING TEXT MANAGER
// MEVCUT EVENTBUS İLE UYUMLU VERSİYON
// NOT: FloatingTextController'dan farklı isim (duplicate önleme)
// ═══════════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using SparkShot.Core; // MEVCUT EVENTBUS NAMESPACE'İ

namespace SparkShot.UI
{
    /// <summary>
    /// Floating text yöneticisi.
    /// Object pooling ile performans optimize.
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        #region ═══════════════════════════════════════════════════════════════
        // SINGLETON
        #endregion ════════════════════════════════════════════════════════════
        
        private static FloatingTextManager _instance;
        public static FloatingTextManager Instance => _instance;
        
        #region ═══════════════════════════════════════════════════════════════
        // SERIALIZED FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        [Header("═══════════════════════════════════════════")]
        [Header("REFERENCES")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private GameObject floatingTextPrefab;
        
        [SerializeField]
        private Transform textContainer;
        
        [SerializeField]
        private Camera mainCamera;
        
        [Header("═══════════════════════════════════════════")]
        [Header("POOL SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        [Range(5, 30)]
        private int initialPoolSize = 10;
        
        [SerializeField]
        [Range(10, 50)]
        private int maxPoolSize = 20;
        
        [Header("═══════════════════════════════════════════")]
        [Header("RICOCHET SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        [Range(0.7f, 0.95f)]
        private float ricochetScreenY = 0.85f;
        
        [SerializeField]
        private float ricochetFontSize = 28f;
        
        [SerializeField]
        private Color ricochetColor = new Color(1f, 0.8f, 0.2f);
        
        [SerializeField]
        private float ricochetDuration = 0.8f;
        
        [SerializeField]
        private float ricochetFloatDistance = 40f;
        
        [Header("═══════════════════════════════════════════")]
        [Header("PERFECT SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private float perfectFontSize = 36f;
        
        [SerializeField]
        private Color perfectColor = new Color(0.3f, 1f, 0.5f);
        
        [SerializeField]
        private float perfectDuration = 1f;
        
        [SerializeField]
        private float perfectScalePunch = 1.3f;
        
        [Header("═══════════════════════════════════════════")]
        [Header("COMBO MILESTONE SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private float comboFontSize = 48f;
        
        [SerializeField]
        private float comboDuration = 1.2f;
        
        [SerializeField]
        private Color comboColor = Color.yellow;
        
        #region ═══════════════════════════════════════════════════════════════
        // PRIVATE FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        private Queue<GameObject> _textPool;
        private List<GameObject> _activeTexts;
        
        #region ═══════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        #endregion ════════════════════════════════════════════════════════════
        
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            
            ValidateReferences();
            InitializePool();
        }
        
        private void OnEnable()
        {
            SubscribeToEvents();
        }
        
        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // INITIALIZATION
        #endregion ════════════════════════════════════════════════════════════
        
        private void ValidateReferences()
        {
            if (floatingTextPrefab == null)
            {
                Debug.LogWarning("[FloatingTextManager] Floating Text Prefab atanmamış! Runtime'da text oluşturulamaz.");
            }
            
            if (textContainer == null)
            {
                textContainer = transform;
            }
            
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
        }
        
        private void InitializePool()
        {
            _textPool = new Queue<GameObject>();
            _activeTexts = new List<GameObject>();
            
            if (floatingTextPrefab == null) return;
            
            for (int i = 0; i < initialPoolSize; i++)
            {
                CreatePooledObject();
            }
        }
        
        private GameObject CreatePooledObject()
        {
            if (floatingTextPrefab == null) return null;
            
            GameObject obj = Instantiate(floatingTextPrefab, textContainer);
            obj.SetActive(false);
            _textPool.Enqueue(obj);
            return obj;
        }
        
        private GameObject GetFromPool()
        {
            if (_textPool.Count == 0)
            {
                if (_activeTexts.Count < maxPoolSize)
                {
                    return CreatePooledObject();
                }
                else if (_activeTexts.Count > 0)
                {
                    ReturnToPool(_activeTexts[0]);
                }
            }
            
            if (_textPool.Count > 0)
            {
                GameObject obj = _textPool.Dequeue();
                _activeTexts.Add(obj);
                return obj;
            }
            
            return null;
        }
        
        private void ReturnToPool(GameObject obj)
        {
            if (obj == null) return;
            
            obj.SetActive(false);
            _activeTexts.Remove(obj);
            _textPool.Enqueue(obj);
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // EVENT SUBSCRIPTIONS - MEVCUT EVENTBUS KULLANIMI
        #endregion ════════════════════════════════════════════════════════════
        
        private void SubscribeToEvents()
        {
            EventBus.Subscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Subscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Subscribe<ComboMilestoneEvent>(OnComboMilestone);
        }
        
        private void UnsubscribeFromEvents()
        {
            EventBus.Unsubscribe<RicochetTriggeredEvent>(OnRicochet);
            EventBus.Unsubscribe<PerfectLaunchEvent>(OnPerfectLaunch);
            EventBus.Unsubscribe<ComboMilestoneEvent>(OnComboMilestone);
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // EVENT HANDLERS
        #endregion ════════════════════════════════════════════════════════════
        
        private void OnRicochet(RicochetTriggeredEvent e)
        {
            // EKRANIN ÜST KISMINDA göster (ortada DEĞİL!)
            Vector3 screenPos = new Vector3(
                Screen.width * 0.5f,
                Screen.height * ricochetScreenY,
                0f
            );
            
            ShowText(
                $"RICOCHET x{e.ComboCount}",
                screenPos,
                ricochetColor,
                ricochetFontSize,
                ricochetDuration,
                ricochetFloatDistance,
                1f
            );
        }
        
        private void OnPerfectLaunch(PerfectLaunchEvent e)
        {
            Vector3 screenPos = WorldToScreenPosition(e.Position);
            screenPos.y += 100f;
            
            ShowText(
                "PERFECT!",
                screenPos,
                perfectColor,
                perfectFontSize,
                perfectDuration,
                50f,
                perfectScalePunch
            );
        }
        
        private void OnComboMilestone(ComboMilestoneEvent e)
        {
            Vector3 screenPos = new Vector3(
                Screen.width * 0.5f,
                Screen.height * 0.5f,
                0f
            );
            
            string text = GetComboText(e.ComboCount);
            
            ShowText(
                text,
                screenPos,
                comboColor,
                comboFontSize,
                comboDuration,
                30f,
                1.5f
            );
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // SHOW TEXT
        #endregion ════════════════════════════════════════════════════════════
        
        private void ShowText(string text, Vector3 screenPosition, Color color, float fontSize,
                              float duration, float floatDistance, float scalePunch)
        {
            GameObject obj = GetFromPool();
            if (obj == null) return;
            
            obj.transform.position = screenPosition;
            obj.SetActive(true);
            
            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            if (tmp == null)
            {
                tmp = obj.GetComponentInChildren<TextMeshProUGUI>();
            }
            
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = color;
                tmp.fontSize = fontSize;
                tmp.alpha = 1f;
            }
            
            StartCoroutine(AnimateText(obj, tmp, duration, floatDistance, scalePunch));
        }
        
        private IEnumerator AnimateText(GameObject obj, TextMeshProUGUI tmp,
                                        float duration, float floatDistance, float scalePunch)
        {
            if (obj == null) yield break;
            
            Vector3 startPos = obj.transform.position;
            Vector3 startScale = Vector3.one;
            float elapsed = 0f;
            
            if (scalePunch > 1f)
            {
                obj.transform.localScale = startScale * scalePunch;
            }
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                float easeT = 1f - (1f - t) * (1f - t); // EaseOutQuad
                obj.transform.position = startPos + Vector3.up * (floatDistance * easeT);
                
                if (scalePunch > 1f && t < 0.3f)
                {
                    float scaleT = t / 0.3f;
                    obj.transform.localScale = Vector3.Lerp(startScale * scalePunch, startScale, scaleT);
                }
                
                if (tmp != null && t > 0.6f)
                {
                    float alphaT = (t - 0.6f) / 0.4f;
                    tmp.alpha = 1f - alphaT;
                }
                
                yield return null;
            }
            
            ReturnToPool(obj);
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // HELPERS
        #endregion ════════════════════════════════════════════════════════════
        
        private Vector3 WorldToScreenPosition(Vector3 worldPos)
        {
            if (mainCamera != null)
            {
                return mainCamera.WorldToScreenPoint(worldPos);
            }
            return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        }
        
        private string GetComboText(int combo)
        {
            if (combo >= 100) return $"LEGENDARY!\nx{combo}";
            if (combo >= 50) return $"EPIC!\nx{combo}";
            if (combo >= 25) return $"GREAT!\nx{combo}";
            return $"NICE!\nx{combo}";
        }
        
        /// <summary>
        /// Dışarıdan text göstermek için
        /// </summary>
        public void ShowFloatingText(string text, Vector3 worldPosition, Color color)
        {
            Vector3 screenPos = WorldToScreenPosition(worldPosition);
            ShowText(text, screenPos, color, 24f, 1f, 40f, 1f);
        }
    }
}