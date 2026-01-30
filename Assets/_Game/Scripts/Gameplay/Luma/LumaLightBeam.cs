// Assets/_Game/Scripts/Gameplay/Luma/LumaLightBeam.cs
using UnityEngine;
using System.Collections.Generic;
using SparkShot.Core;

namespace SparkShot.Gameplay
{
    public class LumaLightBeam : MonoBehaviour
    {
        [Header("=== REFERANSLAR ===")]
        [SerializeField] private LineRenderer _lineRenderer;
        [SerializeField] private Transform _spark;
        [SerializeField] private LumaController _luma;

        [Header("=== IŞIK AYARLARI ===")]
        [SerializeField] private float _maxRayDistance = 20f;
        [SerializeField] private int _maxBounces = 3;
        [SerializeField] private float _lineWidth = 0.1f;
        [SerializeField] private Color _normalColor = Color.cyan;
        [SerializeField] private Color _bounceColor = Color.yellow;
        [SerializeField] private Color _dangerColor = Color.red;

        [Header("=== LAYER AYARLARI ===")]
        [SerializeField] private LayerMask _planetLayer;

        private bool _isAiming = false;
        private Vector2 _aimDirection;
        private List<Vector3> _trajectoryPoints = new List<Vector3>();

        private void Start()
        {
            if (_lineRenderer == null)
            {
                _lineRenderer = gameObject.AddComponent<LineRenderer>();
            }

            SetupLineRenderer();

            if (_spark == null)
            {
                var spark = FindFirstObjectByType<SparkController>();
                if (spark != null) _spark = spark.transform;
            }

            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void SetupLineRenderer()
        {
            _lineRenderer.startWidth = _lineWidth;
            _lineRenderer.endWidth = _lineWidth * 0.5f;
            _lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            _lineRenderer.startColor = _normalColor;
            _lineRenderer.endColor = _normalColor;
            _lineRenderer.positionCount = 0;
            _lineRenderer.enabled = false;
        }

        private void Update()
        {
            if (!_isAiming || _spark == null) return;

            CalculateTrajectory();
            DrawTrajectory();
        }

        public void StartAiming(Vector2 direction)
        {
            _isAiming = true;
            _aimDirection = direction.normalized;
            _lineRenderer.enabled = true;

            if (_luma != null)
            {
                _luma.SetAimMode(true);
            }
        }

        public void UpdateAim(Vector2 direction)
        {
            _aimDirection = direction.normalized;
        }

        public void StopAiming()
        {
            _isAiming = false;
            _lineRenderer.enabled = false;
            _trajectoryPoints.Clear();

            if (_luma != null)
            {
                _luma.SetAimMode(false);
            }
        }

        private void CalculateTrajectory()
        {
            _trajectoryPoints.Clear();

            Vector2 currentPos = _spark.position;
            Vector2 currentDir = _aimDirection;
            float remainingDistance = _maxRayDistance;
            int bounceCount = 0;

            _trajectoryPoints.Add(currentPos);

            while (remainingDistance > 0 && bounceCount < _maxBounces)
            {
                RaycastHit2D hit = Physics2D.Raycast(currentPos, currentDir, remainingDistance, _planetLayer);

                if (hit.collider != null)
                {
                    _trajectoryPoints.Add(hit.point);

                    Planet planet = hit.collider.GetComponent<Planet>();
                    if (planet != null)
                    {
                        PlanetType type = planet.GetPlanetType();

                        if (type == PlanetType.Bouncer)
                        {
                            // Sekme!
                            currentDir = Vector2.Reflect(currentDir, hit.normal);
                            currentPos = hit.point + currentDir * 0.1f;
                            remainingDistance -= hit.distance;
                            bounceCount++;
                        }
                        else if (type == PlanetType.Normal || type == PlanetType.Ice)
                        {
                            // Yörüngeye girer, dur
                            break;
                        }
                        else if (type == PlanetType.Void || type == PlanetType.Lava || type == PlanetType.BlackHole)
                        {
                            // Tehlikeli!
                            break;
                        }
                        else
                        {
                            break;
                        }
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    _trajectoryPoints.Add(currentPos + currentDir * remainingDistance);
                    break;
                }
            }
        }

        private void DrawTrajectory()
        {
            if (_trajectoryPoints.Count < 2)
            {
                _lineRenderer.positionCount = 0;
                return;
            }

            _lineRenderer.positionCount = _trajectoryPoints.Count;

            for (int i = 0; i < _trajectoryPoints.Count; i++)
            {
                _lineRenderer.SetPosition(i, _trajectoryPoints[i]);
            }

            if (_trajectoryPoints.Count > 2)
            {
                _lineRenderer.startColor = _bounceColor;
                _lineRenderer.endColor = _bounceColor;
            }
            else
            {
                _lineRenderer.startColor = _normalColor;
                _lineRenderer.endColor = _normalColor;
            }

            if (_luma != null && _trajectoryPoints.Count > 0)
            {
                Vector3 targetPos = _trajectoryPoints[_trajectoryPoints.Count - 1];
                _luma.SetTargetPosition(targetPos);
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState != GameState.Playing)
            {
                StopAiming();
            }
        }
    }
}