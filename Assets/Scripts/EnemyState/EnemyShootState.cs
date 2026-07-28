using UnityEngine;

public class EnemyShootState : EnemyState
{
    private float shootTimer;
    private float shootCooldown = 2f; 
    public EnemyShootState(EnemyStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;


        Shoot();
        shootTimer = 0f;
    }

    public override void LogicUpdate()
    {
        shootTimer += Time.deltaTime;

        if (shootTimer >= shootCooldown)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
    }

    private void Shoot()
    {
        if (stateMachine.projectilePrefab != null && stateMachine.firePoint != null)
        {
            GameObject bullet = Object.Instantiate(
                stateMachine.projectilePrefab,
                stateMachine.firePoint.position,
                stateMachine.firePoint.rotation
            );

            if (stateMachine.transform.localScale.x < 0)
            {
                bullet.transform.Rotate(0f, 180f, 0f);
            }
        }
    }
}