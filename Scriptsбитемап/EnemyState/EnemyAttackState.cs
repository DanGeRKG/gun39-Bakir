using UnityEngine;

public class EnemyAttackState : EnemyState
{
    private float attackTimer;
    private float attackDuration = 1.5f; 

    public EnemyAttackState(EnemyStateMachine stateMachine) : base(stateMachine) { }

    public override void Enter()
    {
        stateMachine.rb.velocity = Vector2.zero;

        stateMachine.animator.SetTrigger("Attack");

        Collider2D[] hitPlayers = Physics2D.OverlapCircleAll(stateMachine.transform.position, stateMachine.attackRange);

        foreach (Collider2D hit in hitPlayers)
        {
            if (hit.CompareTag("Player"))
            {
                Health playerHealth = hit.GetComponent<Health>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(stateMachine.damage);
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