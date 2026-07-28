using System.Collections;
using UnityEngine;

namespace Netologia.Quest.Characters
{
    // Структура точки патрулирования (строго по ТЗ)
    [System.Serializable]
    public struct PatrolPoint
    {
        [Tooltip("Координаты точки, куда пойдет бот")]
        public Vector3 Position;
        [Tooltip("Минимальное и максимальное время ожидания на точке")]
        public Interval WaitTime;
    }

    // Поведение рабочего в фоновом режиме (Патрулирование)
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
            // Если точки заданы - запускаем цикл патрулирования
            if (_points != null && _points.Length > 0)
            {
                StartCoroutine(PatrolRoutine());
            }
        }

        private IEnumerator PatrolRoutine()
        {
            while (true)
            {
                // Если с ботом сейчас говорит курьер (MoveAccess == false), бот должен стоять и ждать
                if (_character != null && !_character.MoveAccess)
                {
                    if (_agent.isOnNavMesh) _agent.isStopped = true;
                    yield return null;
                    continue; // Ждем окончания диалога
                }

                if (_agent.isOnNavMesh) _agent.isStopped = false;

                // 1. Отправляем бота в текущую точку
                SetPosition(_points[_currentPointIndex].Position);

                // 2. Ждем, пока он не дойдет до цели (используем твое свойство IsMove из BaseMovement)
                while (IsMove)
                {
                    yield return null; // Проверяем каждый кадр
                }

                // 3. Бот дошел! Вычисляем случайное время ожидания из интервала
                float waitTime = _points[_currentPointIndex].WaitTime.Random;
                yield return new WaitForSeconds(waitTime);

                // 4. Переключаемся на следующую точку (если дошли до конца массива - идем в нулевую)
                _currentPointIndex = (_currentPointIndex + 1) % _points.Length;
            }
        }
    }
}