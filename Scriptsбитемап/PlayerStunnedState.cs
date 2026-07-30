using UnityEngine;

public class PlayerStunnedState : PlayerState
{
    private float stunTimer;
    private float stunDuration = 0.4f; 

    public PlayerStunnedState(PlayerStateMachine stateMachine) : base(stateMachine) { }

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