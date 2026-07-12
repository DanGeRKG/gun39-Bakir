using UnityEngine;

public class SearchState : IEnemyState
{
    private float _searchTimer;
    private bool _reachedPoint;

    public void Enter(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isWalking", true);
        enemy.agent.SetDestination(enemy.lastKnownPlayerPos);
        _reachedPoint = false;
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        if (enemy.CanSeePlayer())
        {
            enemy.ChangeState(new ChaseState());
            return;
        }

        if (!_reachedPoint && !enemy.agent.pathPending && enemy.agent.remainingDistance < 0.5f)
        {
            _reachedPoint = true;
            _searchTimer = 4f; 
            enemy.animator.SetBool("isWalking", false);
            enemy.animator.SetBool("isIdle", true);
        }

        if (_reachedPoint)
        {
            enemy.transform.Rotate(0, 45f * Time.deltaTime, 0); 
            _searchTimer -= Time.deltaTime;

            if (_searchTimer <= 0f)
            {
                enemy.ChangeState(new PatrolState()); 
            }
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isIdle", false);
        enemy.animator.SetBool("isWalking", false);
    }
}