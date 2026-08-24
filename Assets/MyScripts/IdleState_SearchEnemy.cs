using GameECS;
using UnityEngine;

namespace Game.GameEngine.Ecs
{
    public sealed class IdleState_SearchEnemy : IIdleState
    {
        private const float SIGHT_RADIUS = 7.0f; 
        private EcsPool<TransformComponent> transformPool;
        private EcsPool<CommandRequest> commandPool;

        public void OnEnter(int entity) { }
        public void OnExit(int entity) { }

        public void OnUpdate(int entity)
        {
            ref var myTransform = ref this.transformPool.GetComponent(entity).value;

            Collider[] hits = Physics.OverlapSphere(myTransform.position, SIGHT_RADIUS);

            foreach (var hit in hits)
            {
                if (hit.CompareTag("Enemy"))
                {
                    var enemyEntity = hit.GetComponentInParent<Entity>();
                    if (enemyEntity != null && enemyEntity.IsExists())
                    {
                        this.commandPool.SetComponent(entity, new CommandRequest
                        {
                            type = CommandType.ATTACK_TARGET,
                            args = enemyEntity,
                            status = CommandStatus.IDLE
                        });
                        break; 
                    }
                }
            }
        }
    }
}