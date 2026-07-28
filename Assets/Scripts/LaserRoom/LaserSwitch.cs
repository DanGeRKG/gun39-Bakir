using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace Netologia.Quest.LaserRoom
{
    // Этот скрипт вешается на куб-зеркало
    public class LaserSwitch : MonoBehaviour
    {
        [SerializeField, Tooltip("Ссылка на отражатель (если пусто, найдет сам)")]
        private LaserReflector _reflector;

        [SerializeField, Tooltip("Дистанция взаимодействия (радиус подхода)")]
        private float _interactDistance = 2.5f;

        private Transform _player;
        private NavMeshAgent _playerAgent;
        private bool _isWaitingForPlayer = false;

        private void Start()
        {
            if (_reflector == null)
            {
                _reflector = GetComponent<LaserReflector>();
            }

            // Находим игрока на сцене (по тегу Player или по NavMeshAgent)
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null)
            {
                var agent = FindObjectOfType<NavMeshAgent>();
                if (agent != null) playerObj = agent.gameObject;
            }

            if (playerObj != null)
            {
                _player = playerObj.transform;
                _playerAgent = playerObj.GetComponent<NavMeshAgent>();
            }
            else
            {
                Debug.LogWarning("[LaserSwitch] Игрок не найден на сцене! Проверьте тег 'Player' или компонент NavMeshAgent.");
            }
        }

        private void Update()
        {
            if (_player == null) return;

            float currentDistance = Vector3.Distance(_player.position, transform.position);

            // 1. Способ 1: Нажатие E или Пробела, когда игрок стоит рядом с кубом
            if (currentDistance <= _interactDistance)
            {
                if (Keyboard.current != null &&
                   (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                {
                    RotateMirror();
                    _isWaitingForPlayer = false;
                    return;
                }
            }

            // 2. Способ 2 и 3: Клик левой кнопкой мыши по зеркалу
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                RaycastHit[] hits = Physics.RaycastAll(ray, 100f, Physics.AllLayers, QueryTriggerInteraction.Collide);

                foreach (var hit in hits)
                {
                    if (hit.collider.gameObject == gameObject || hit.transform.IsChildOf(transform) || transform.IsChildOf(hit.transform))
                    {
                        Debug.Log("[LaserSwitch] Клик по зеркалу зарегистрирован!");

                        if (currentDistance <= _interactDistance)
                        {
                            // Игрок уже рядом — поворачиваем сразу!
                            RotateMirror();
                            _isWaitingForPlayer = false;
                        }
                        else if (_playerAgent != null)
                        {
                            // Игрок далеко — отправляем его к кубу
                            _playerAgent.SetDestination(transform.position);
                            _isWaitingForPlayer = true;
                            Debug.Log("[LaserSwitch] Игрок бежит к зеркалу...");
                        }
                        break;
                    }
                }
            }

            // 3. Автоматический поворот, когда прибежавший игрок пересекает дистанцию
            if (_isWaitingForPlayer)
            {
                if (currentDistance <= _interactDistance)
                {
                    Debug.Log("[LaserSwitch] Игрок прибежал к зеркалу!");
                    if (_playerAgent != null && _playerAgent.hasPath)
                    {
                        _playerAgent.ResetPath(); // Останавливаем курьера
                    }
                    RotateMirror();
                    _isWaitingForPlayer = false;
                }
            }
        }

        private void RotateMirror()
        {
            if (_reflector != null)
            {
                _reflector.Interact();
                Debug.Log("<color=cyan><b>[LaserSwitch]</b> Зеркало успешно повернуто!</color>");
            }
            else
            {
                Debug.LogError("[LaserSwitch] Не найден компонент LaserReflector на кубе!");
            }
        }

        // Рисует желтую сферу радиуса взаимодействия в окне Scene
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactDistance);
        }
    }
}