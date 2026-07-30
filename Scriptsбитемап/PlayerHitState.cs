using UnityEngine;

public class PlayerHitState : PlayerState
{
    private float attackTimer;
    private float attackDuration = 0.5f; 

    public PlayerHitState(PlayerStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;
        stateMachine.animator.SetTrigger("Attack");

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(stateMachine.attackPoint.position, stateMachine.attackRange);

        foreach (Collider2D enemy in hitEnemies)
        {
            if (enemy.CompareTag("Enemy"))
            {
                Health enemyHealth = enemy.GetComponent<Health>();
                if (enemyHealth != null)
                {
                    enemyHealth.TakeDamage(stateMachine.punchDamage);
                }
            }
        }

        attackTimer = 0f;
    }

    public override void LogicUpdate()
    {
        attackTimer += Time.deltaTime;

        if (attackTimer >= attackDuration)
        {
            stateMachine.ChangeState(stateMachine.IdleState);
        }
    }
}