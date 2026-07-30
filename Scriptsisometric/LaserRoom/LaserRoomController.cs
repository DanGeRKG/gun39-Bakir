using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    public class LaserRoomController : MonoBehaviour
    {
        [SerializeField, Tooltip("Перетащи сюда все приемники (LaserReceiver), которые нужно включить")]
        private LaserReceiver[] _receivers;

        [SerializeField, Tooltip("Информация о квесте, который выполнится при решении головоломки (необязательно)")]
        private QuestInfo _associatedQuest;

        private bool _isSolved = false;

        private void Update()
        {
            if (_isSolved) return;
            if (_receivers == null || _receivers.Length == 0) return;

            bool allActive = true;
            foreach (var receiver in _receivers)
            {
                if (receiver == null || !receiver.IsActive)
                {
                    allActive = false;
                    break;
                }
            }

            if (allActive)
            {
                _isSolved = true;
                PuzzleSolved();
            }
        }

        private void PuzzleSolved()
        {
            Debug.Log("<color=green><b>[Головоломка]</b> Все лазеры подсвечены! Задание выполнено!</color>");

            if (_associatedQuest != null)
            {
                _associatedQuest.State = QuestInfo.Status.Complete;
                InformationBureau.CallOnQuestChanged(_associatedQuest);
            }
        }
    }
}