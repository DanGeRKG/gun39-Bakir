using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    // Вешается на объект-приемник
    public class LaserReceiver : MonoBehaviour
    {
        public LaserColor TargetColor;
        public bool IsActive { get; private set; }

        private bool _hitThisFrame;

        // Этот метод будет вызывать сам лазер каждый кадр, пока светит на нас
        public void ReceiveLaser(LaserColor color)
        {
            if (color == TargetColor)
            {
                _hitThisFrame = true;
            }
        }

        private void LateUpdate()
        {
            // Если в этом кадре в нас светил правильный луч — мы включены
            IsActive = _hitThisFrame;

            // Сбрасываем флаг для проверки в следующем кадре
            _hitThisFrame = false;
        }
    }
}
