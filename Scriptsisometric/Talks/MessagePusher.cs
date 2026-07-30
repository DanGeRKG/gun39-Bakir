using System.Collections;
using Netologia.Quest.Interfaces;
using Netologia.Quest.Objects;
using UnityEngine;

namespace Netologia.Quest.Talks
{
    public class MessagePusher : MonoBehaviour
    {
        [Header("Настройки UI")]
        [SerializeField, Tooltip("Префаб окна с текстом (MessageElement)")]
        private MessageElement _messagePrefab;
        [SerializeField, Tooltip("Время отображения сообщения на экране")]
        private float _showDuration = 3f;

        [Header("Настройки реплик")]
        [SerializeField, Tooltip("Тип рабочих фраз (WorkMessageSettings)")]
        private WorkerFeatureFlag _workerFlag = WorkerFeatureFlag.Beginner;
        [SerializeField, Tooltip("Тип личных фраз (CharacterMessageSettings)")]
        private CharacterFeatureFlag _characterFlag = CharacterFeatureFlag.Stranger;
        [SerializeField, Tooltip("Интервал между случайными рабочими репликами")]
        private Interval _talkInterval = new Interval(5f, 15f);

        private MessageElement _uiElement;
        private bool _isLocked;
        private Coroutine _hideRoutine;

        private void Start()
        {
            var root = FindObjectOfType<MessageRootTag>();

            if (_messagePrefab != null && root != null)
            {
                _uiElement = Instantiate(_messagePrefab, root.transform);
                _uiElement.Disable();
            }

            StartCoroutine(WorkTalkRoutine());
        }

        private void Update()
        {
            if (_uiElement != null && _uiElement.gameObject.activeSelf)
            {
                Vector3 headPosition = transform.position + Vector3.up * 2.2f;
                _uiElement.Transform.position = Camera.main.WorldToScreenPoint(headPosition);
            }
        }

        public void LockMessage(bool value)
        {
            _isLocked = value;
            if (_isLocked && _uiElement != null)
            {
                _uiElement.Disable();
            }
        }

        public void CharacterPush()
        {
            if (_uiElement == null) return;

            var msg = Director.Personal[(int)_characterFlag];
            _uiElement.CharacterPush(msg);
            ShowMessage();
        }

        private IEnumerator WorkTalkRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(_talkInterval.Random);

                if (!_isLocked && _uiElement != null)
                {
                    var msg = Director.Work[(int)_workerFlag];
                    _uiElement.WorkPush(msg);
                    ShowMessage();
                }
            }
        }

        private void ShowMessage()
        {
            _uiElement.Enable();

            if (_hideRoutine != null) StopCoroutine(_hideRoutine);
            _hideRoutine = StartCoroutine(HideRoutine());
        }

        private IEnumerator HideRoutine()
        {
            yield return new WaitForSeconds(_showDuration);
            _uiElement.Disable();
        }

        private void OnDestroy()
        {
            if (_uiElement != null) Destroy(_uiElement.gameObject);
        }
    }
}