using UnityEngine;

namespace Netologia.Quest.LaserRoom
{
    public class LaserReceiver : MonoBehaviour
    {
        public LaserColor TargetColor;
        public bool IsActive { get; private set; }

        private bool _hitThisFrame;

        public void ReceiveLaser(LaserColor color)
        {
            if (color == TargetColor)
            {
                _hitThisFrame = true;
            }
        }

        private void LateUpdate()
        {
            IsActive = _hitThisFrame;

            _hitThisFrame = false;
        }
    }
}
