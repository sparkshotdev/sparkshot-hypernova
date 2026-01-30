// ═══════════════════════════════════════════════════════════════════════════════
// SPARKSHOT: HYPERNOVA — TRAJECTORY RENDERER
// Outline'lı nişan çizgisi
// ═══════════════════════════════════════════════════════════════════════════════

using UnityEngine;

namespace SparkShot.Gameplay.Aiming
{
    /// <summary>
    /// Gelişmiş trajectory renderer.
    /// İki katmanlı: outline + ana çizgi.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class TrajectoryRenderer : MonoBehaviour
    {
        #region ═══════════════════════════════════════════════════════════════
        // SERIALIZED FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        [Header("═══════════════════════════════════════════")]
        [Header("LINE RENDERERS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private LineRenderer mainLine;
        
        [SerializeField]
        private LineRenderer outlineLine;
        
        [Header("═══════════════════════════════════════════")]
        [Header("SETTINGS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private float mainWidth = 0.08f;
        
        [SerializeField]
        private float outlineWidth = 0.14f;
        
        [SerializeField]
        private Color mainColor = new Color(1f, 0.4f, 0.7f, 1f);
        
        [SerializeField]
        private Color outlineColor = new Color(0f, 0f, 0f, 0.8f);
        
        [SerializeField]
        [Range(10, 50)]
        private int segments = 25;
        
        [Header("═══════════════════════════════════════════")]
        [Header("PHYSICS")]
        [Header("═══════════════════════════════════════════")]
        
        [SerializeField]
        private float predictionTime = 1.5f;
        
        [SerializeField]
        private float gravity = -9.81f;
        
        [SerializeField]
        private bool isVisible = true;
        
        #region ═══════════════════════════════════════════════════════════════
        // PRIVATE FIELDS
        #endregion ════════════════════════════════════════════════════════════
        
        private Vector3[] _trajectoryPoints;
        private bool _isInitialized;
        
        #region ═══════════════════════════════════════════════════════════════
        // UNITY LIFECYCLE
        #endregion ════════════════════════════════════════════════════════════
        
        private void Awake()
        {
            Initialize();
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // INITIALIZATION
        #endregion ════════════════════════════════════════════════════════════
        
        private void Initialize()
        {
            if (mainLine == null)
            {
                mainLine = GetComponent<LineRenderer>();
                if (mainLine == null)
                {
                    mainLine = gameObject.AddComponent<LineRenderer>();
                }
            }
            
            if (outlineLine == null)
            {
                GameObject outlineObj = new GameObject("TrajectoryOutline");
                outlineObj.transform.SetParent(transform);
                outlineObj.transform.localPosition = Vector3.zero;
                outlineLine = outlineObj.AddComponent<LineRenderer>();
            }
            
            ApplyLineSettings();
            
            _trajectoryPoints = new Vector3[segments];
            _isInitialized = true;
            
            SetVisible(false);
        }
        
        private void ApplyLineSettings()
        {
            if (mainLine != null)
            {
                mainLine.startWidth = mainWidth;
                mainLine.endWidth = mainWidth * 0.5f;
                mainLine.startColor = mainColor;
                mainLine.endColor = new Color(mainColor.r, mainColor.g, mainColor.b, 0.3f);
                mainLine.sortingOrder = 100;
                mainLine.useWorldSpace = true;
                
                if (mainLine.material == null || mainLine.material.name.Contains("Default"))
                {
                    mainLine.material = new Material(Shader.Find("Sprites/Default"));
                }
            }
            
            if (outlineLine != null)
            {
                outlineLine.startWidth = outlineWidth;
                outlineLine.endWidth = outlineWidth * 0.5f;
                outlineLine.startColor = outlineColor;
                outlineLine.endColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.2f);
                outlineLine.sortingOrder = 99;
                outlineLine.useWorldSpace = true;
                
                if (outlineLine.material == null || outlineLine.material.name.Contains("Default"))
                {
                    outlineLine.material = new Material(Shader.Find("Sprites/Default"));
                }
            }
        }
        
        #region ═══════════════════════════════════════════════════════════════
        // PUBLIC API
        #endregion ════════════════════════════════════════════════════════════
        
        public void UpdateTrajectory(Vector3 startPosition, Vector2 direction, float force)
        {
            if (!isVisible || !_isInitialized) return;
            
            Vector2 velocity = direction.normalized * force;
            float timeStep = predictionTime / (segments - 1);
            
            for (int i = 0; i < segments; i++)
            {
                float t = i * timeStep;
                float x = startPosition.x + velocity.x * t;
                float y = startPosition.y + velocity.y * t + 0.5f * gravity * t * t;
                _trajectoryPoints[i] = new Vector3(x, y, 0f);
            }
            
            ApplyPointsToLines();
        }
        
        public void UpdateTrajectory(Vector3[] points)
        {
            if (!isVisible || !_isInitialized) return;
            if (points == null || points.Length == 0) return;
            
            int count = Mathf.Min(points.Length, segments);
            for (int i = 0; i < count; i++)
            {
                _trajectoryPoints[i] = points[i];
            }
            
            ApplyPointsToLines(count);
        }
        
        private void ApplyPointsToLines(int pointCount = -1)
        {
            int count = pointCount > 0 ? pointCount : segments;
            
            if (mainLine != null)
            {
                mainLine.positionCount = count;
                mainLine.SetPositions(_trajectoryPoints);
            }
            
            if (outlineLine != null)
            {
                outlineLine.positionCount = count;
                outlineLine.SetPositions(_trajectoryPoints);
            }
        }
        
        public void SetVisible(bool visible)
        {
            isVisible = visible;
            
            if (mainLine != null)
                mainLine.enabled = visible;
            
            if (outlineLine != null)
                outlineLine.enabled = visible;
        }
        
        public void Clear()
        {
            if (mainLine != null)
                mainLine.positionCount = 0;
            
            if (outlineLine != null)
                outlineLine.positionCount = 0;
        }
        
        public void SetColors(Color main, Color outline)
        {
            mainColor = main;
            outlineColor = outline;
            ApplyLineSettings();
        }
        
        public void SetWidths(float main, float outline)
        {
            mainWidth = main;
            outlineWidth = outline;
            ApplyLineSettings();
        }
    }
}