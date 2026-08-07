using UnityEngine;

namespace MyGame.Optimization
{
    public class AutoDespawn : MonoBehaviour
    {
        [Header("Время жизни объекта (в секундах)")]
        [SerializeField] private float lifetime = 2f;

        private void OnEnable()
        {
            Invoke(nameof(ReturnToPool), lifetime);
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ReturnToPool));
        }

        private void ReturnToPool()
        {
            if (ObjectPool.Instance != null)
            {
                ObjectPool.Instance.Despawn(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}