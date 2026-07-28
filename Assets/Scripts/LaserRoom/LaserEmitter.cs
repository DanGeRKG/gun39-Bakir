using System.Collections.Generic;
using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    [RequireComponent(typeof(LineRenderer))]
    public class LaserEmitter : MonoBehaviour
    {
        public LaserColor Color;
        public int MaxBounces = 5;
        public float MaxDistance = 50f;
        public LayerMask ObstacleLayer = ~0;

        private LineRenderer _lineRenderer;
        private List<Vector3> _points = new List<Vector3>();
        private GameObject _lastHitObject; // Для отслеживания того, во что мы врезались

        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            _lineRenderer.useWorldSpace = true;
            ApplyColor();
        }

        private void OnValidate()
        {
            if (_lineRenderer == null) _lineRenderer = GetComponent<LineRenderer>();
            ApplyColor();
        }

        private void ApplyColor()
        {
            UnityEngine.Color c = UnityEngine.Color.red;
            switch (Color)
            {
                case LaserColor.Red: c = UnityEngine.Color.red; break;
                case LaserColor.Green: c = UnityEngine.Color.green; break;
                case LaserColor.Blue: c = UnityEngine.Color.blue; break;
            }

            _lineRenderer.startColor = c;
            _lineRenderer.endColor = c;

            if (_lineRenderer.sharedMaterial == null)
            {
                _lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            }
        }

        private void Update()
        {
            CastLaser();
        }

        private void CastLaser()
        {
            _points.Clear();

            Vector3 currentPos = transform.position;
            Vector3 currentDir = transform.forward;

            _points.Add(currentPos);

            for (int i = 0; i < MaxBounces; i++)
            {
                if (Physics.Raycast(currentPos, currentDir, out RaycastHit hit, MaxDistance, ObstacleLayer, QueryTriggerInteraction.Ignore))
                {
                    _points.Add(hit.point);

                    if (hit.collider.TryGetComponent(out LaserReflector reflector))
                    {
                        currentDir = Vector3.Reflect(currentDir, hit.normal);
                        currentPos = hit.point + currentDir * 0.15f;
                        _lastHitObject = null; // Сбрасываем логгер
                    }
                    else
                    {
                        if (hit.collider.TryGetComponent(out LaserReceiver receiver))
                        {
                            receiver.ReceiveLaser(Color);
                            _lastHitObject = null;
                        }
                        else
                        {
                            // Если луч врезался не в зеркало и не в приемник — пишем КТО его заблокировал!
                            if (hit.collider.gameObject != _lastHitObject)
                            {
                                Debug.Log($"<color=orange><b>[Лазер]</b> Луч заблокирован объектом: {hit.collider.gameObject.name}</color>");
                                _lastHitObject = hit.collider.gameObject;
                            }
                        }
                        break;
                    }
                }
                else
                {
                    _points.Add(currentPos + currentDir * MaxDistance);
                    break;
                }
            }

            _lineRenderer.positionCount = _points.Count;
            _lineRenderer.SetPositions(_points.ToArray());
        }
    }
}