using UnityEngine;

public class MeleeState : IEnemyState
{
    private float _attackDuration;

    public void Enter(ShrekTzNetology enemy)
    {
        enemy.agent.isStopped = true;
        enemy.animator.SetTrigger("MeleeAttack"); 
        _attackDuration = 1.5f; 
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        _attackDuration -= Time.deltaTime;
        if (_attackDuration <= 0f)
        {
            enemy.ChangeState(new ChaseState()); 
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.agent.isStopped = false;
    }
}