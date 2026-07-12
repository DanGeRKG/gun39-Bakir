using UnityEngine;

public class PatrolState : IEnemyState
{
    private int _currentPointIndex = 0;

    public void Enter(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isWalking", true);
        if (enemy.patrolPoints.Length > 0)
        {
            enemy.agent.SetDestination(enemy.patrolPoints[_currentPointIndex].position);
        }
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        if (enemy.CanSeePlayer())
        {
            enemy.ChangeState(new ChaseState());
            return;
        }

        if (!enemy.agent.pathPending && enemy.agent.remainingDistance < 0.5f)
        {
            enemy.ChangeState(new WaitState());
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isWalking", false);
        _currentPointIndex = (_currentPointIndex + 1) % enemy.patrolPoints.Length;
    }
}