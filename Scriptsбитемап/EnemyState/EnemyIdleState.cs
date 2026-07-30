using UnityEngine;

public class EnemyIdleState : EnemyState
{
    public float detectionRange = 8f; 

    public EnemyIdleState(EnemyStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;
        stateMachine.animator.SetFloat("Speed", 0f); 
    }

    public override void LogicUpdate()
    {
        if (stateMachine.player != null)
        {
            float distanceToPlayer = Vector2.Distance(stateMachine.transform.position, stateMachine.player.position);

            if (distanceToPlayer <= detectionRange)
            {
                stateMachine.ChangeState(stateMachine.MovingState);
            }
        }
    }
}