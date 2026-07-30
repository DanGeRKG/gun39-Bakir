using UnityEngine;

public class EnemyHittedState : EnemyState
{
    private float stunTimer;
    private float stunDuration = 0.4f;

    public EnemyHittedState(EnemyStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;

        stateMachine.animator.SetTrigger("Hurt");

        stunTimer = 0f;
    }

    public override void LogicUpdate()
    {
        stunTimer += Time.deltaTime;

        if (stunTimer >= stunDuration)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
    }
}