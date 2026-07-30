using UnityEngine;

public class EnemyMovingState : EnemyState
{
    public float loseSightRange = 10f; 

    public EnemyMovingState(EnemyStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.animator.SetFloat("Speed", 1f); 
    }

    public override void PhysicsUpdate()
    {
        if (stateMachine.player == null) return;

        float distanceToPlayer = Vector2.Distance(stateMachine.transform.position, stateMachine.player.position);

        bool isAlignedY = Mathf.Abs(stateMachine.player.position.y - stateMachine.transform.position.y) < 0.5f;

        if (distanceToPlayer <= stateMachine.attackRange && isAlignedY)
        {
            if (stateMachine.isRanged)
            {
                stateMachine.ChangeState(stateMachine.ShootState);
            }
            else
            {
                stateMachine.ChangeState(stateMachine.AttackState);
            }
        }
        else if (distanceToPlayer > loseSightRange)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
        else
        {
            Vector2 direction = (stateMachine.player.position - stateMachine.transform.position).normalized;
            stateMachine.rb.velocity = direction * stateMachine.moveSpeed;

            Vector3 scale = stateMachine.transform.localScale;

            if (direction.x > 0)
                scale.x = -Mathf.Abs(scale.x);
            else if (direction.x < 0)
                scale.x = Mathf.Abs(scale.x);

            stateMachine.transform.localScale = scale;
        }
    }

    public override void Exit()
    {
        stateMachine.rb.velocity = Vector2.zero;
    }
}