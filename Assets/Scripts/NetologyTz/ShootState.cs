using UnityEngine;

public class ShootState : IEnemyState
{
    private float _shootTimer;

    public void Enter(ShrekTzNetology enemy)
    {
        enemy.agent.isStopped = true;
        enemy.animator.SetBool("isShooting", true);
        _shootTimer = 2f; 
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        Vector3 dir = (enemy.player.position - enemy.transform.position).normalized;
        enemy.transform.rotation = Quaternion.Slerp(enemy.transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)), Time.deltaTime * 5f);

        _shootTimer -= Time.deltaTime;

        if (_shootTimer <= 0f || !enemy.CanSeePlayer())
        {
            enemy.ChangeState(new ChaseState());
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.agent.isStopped = false;
        enemy.animator.SetBool("isShooting", false);
    }
}