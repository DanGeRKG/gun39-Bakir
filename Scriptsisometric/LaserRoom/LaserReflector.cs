using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    public class LaserReflector : MonoBehaviour
    {
        [SerializeField, Tooltip("Угол поворота при взаимодействии")]
        private float _rotationAngle = 90f;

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