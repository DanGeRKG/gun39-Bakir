using UnityEngine;

public class WaitState : IEnemyState
{
    private float _waitTimer;

    public void Enter(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isIdle", true);
        enemy.agent.isStopped = true;
        _waitTimer = Random.Range(2f, 4f); 
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        if (enemy.CanSeePlayer())
        {
            enemy.ChangeState(new ChaseState());
            return;
        }

        _waitTimer -= Time.deltaTime;
        if (_waitTimer <= 0f)
        {
            enemy.ChangeState(new PatrolState());
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isIdle", false);
        enemy.agent.isStopped = false;
    }
}