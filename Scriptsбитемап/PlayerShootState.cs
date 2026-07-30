using UnityEngine;

public class PlayerShootState : PlayerState
{
    private float shootTimer;
    private float shootDuration = 0.5f; 

    public PlayerShootState(PlayerStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;

        stateMachine.animator.SetTrigger("Attack");

        GameObject fireball = Object.Instantiate(
            stateMachine.fireballPrefab,
            stateMachine.firePoint.position,
            stateMachine.firePoint.rotation
        );

        Fireball fireballScript = fireball.GetComponent<Fireball>();
        Health hpComponent = stateMachine.GetComponent<Health>();

        if (fireballScript != null && hpComponent != null)
        {
            fireballScript.SetPlayerHealth(hpComponent);
        }

        if (stateMachine.transform.localScale.x < 0)
        {
            fireball.transform.Rotate(0f, 180f, 0f);
        }

        shootTimer = 0f;
    }

    public override void LogicUpdate()
    {
        shootTimer += Time.deltaTime;
        if (shootTimer >= shootDuration)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
    }
}