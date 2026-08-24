using System.Collections;
using GameECS;
using UnityEngine;

namespace Game.GameEngine.Ecs
{
    public sealed class DestroyObserver_DisableGameObject : IEcsObserver<DestroyEvent>
    {
        private readonly EcsPool<GameObjectComponent> gameObjectPool;
        private readonly EcsPool<AnimatorComponent> animatorPool;

        void IEcsObserver<DestroyEvent>.Handle(int entity, DestroyEvent destroyEvent)
        {
            ref var goComponent = ref this.gameObjectPool.GetComponent(entity);
            var go = goComponent.value;

            if (this.animatorPool.HasComponent(entity))
            {
                var animator = this.animatorPool.GetComponent(entity).value.GetComponent<Animator>();

                animator.SetTrigger("Die");

                go.GetComponent<Entity>().StartCoroutine(DisableAfterDelay(go, 2.0f));
            }
            else
            {
                go.SetActive(false);
            }
        }

        private IEnumerator DisableAfterDelay(GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            go.SetActive(false);
        }
    }
}