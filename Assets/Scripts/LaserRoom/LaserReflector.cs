using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    // Вешается на зеркало/отражатель (обязательно должен быть Collider!)
    public class LaserReflector : MonoBehaviour
    {
        [SerializeField, Tooltip("Угол поворота при взаимодействии")]
        private float _rotationAngle = 90f;

        // Срабатывает при клике мышкой по коллайдеру объекта
        private void OnMouseDown()
        {
            Interact();
        }

        public void Interact()
        {
            transform.Rotate(0, _rotationAngle, 0);
        }
    }
}