using UnityEngine;

public class PlayerIdleState : PlayerState
{
    public PlayerIdleState(PlayerStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.animator.SetFloat("Speed", 0f);
    }

    public override void LogicUpdate()
    {
        if (stateMachine.MovementInput.sqrMagnitude > 0.01f)
        {
            stateMachine.ChangeState(stateMachine.MovingState);
        }
    }
}