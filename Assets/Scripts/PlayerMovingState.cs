using UnityEngine;

public class PlayerMovingState : PlayerState
{
    public PlayerMovingState(PlayerStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.animator.SetFloat("Speed", 1f);
    }

    public override void PhysicsUpdate()
    {
        Vector2 moveDirection = stateMachine.MovementInput.normalized;
        stateMachine.rb.velocity = moveDirection * stateMachine.moveSpeed;

        Vector3 currentScale = stateMachine.transform.localScale;

        if (moveDirection.x > 0)
        {
            currentScale.x = Mathf.Abs(currentScale.x);
        }
        else if (moveDirection.x < 0)
        {
            currentScale.x = -Mathf.Abs(currentScale.x);
        }

        stateMachine.transform.localScale = currentScale;
    }

    public override void LogicUpdate()
    {
        if (stateMachine.MovementInput.sqrMagnitude <= 0.01f)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
    }

    public override void Exit()
    {
        stateMachine.rb.velocity = Vector2.zero;
    }
}