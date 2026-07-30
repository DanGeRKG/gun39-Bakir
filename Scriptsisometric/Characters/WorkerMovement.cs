using System.Collections;
using UnityEngine;

namespace Netologia.Quest.Characters
{
    [System.Serializable]
    public struct PatrolPoint
    {
        [Tooltip("Координаты точки, куда пойдет бот")]
        public Vector3 Position;
        [Tooltip("Минимальное и максимальное время ожидания на точке")]
        public Interval WaitTime;
    }

    public class WorkerMovement : BaseMovement
    {
        [SerializeField, Tooltip("Список точек патрулирования. Если пусто - бот стоит на месте")]
        private PatrolPoint[] _points;

        private int _currentPointIndex = 0;
        private Character _character;

        protected override void Awake()
        {
            base.Awake();
            _character = GetComponent<Character>();
        }

        private void Start()
        {
            if (_points != null && _points.Length > 0)
            {
                StartCoroutine(PatrolRoutine());
            }
        }

        private IEnumerator PatrolRoutine()
        {
            while (true)
            {
                if (_character != null && !_character.MoveAccess)
                {
                    if (_agent.isOnNavMesh) _agent.isStopped = true;
                    yield return null;
                    continue; 
                }

                if (_agent.isOnNavMesh) _agent.isStopped = false;

                SetPosition(_points[_currentPointIndex].Position);

                while (IsMove)
                {
                    yield return null; 
                }

                float waitTime = _points[_currentPointIndex].WaitTime.Random;
                yield return new WaitForSeconds(waitTime);

                _currentPointIndex = (_currentPointIndex + 1) % _points.Length;
            }
        }
    }
}