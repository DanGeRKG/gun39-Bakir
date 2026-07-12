using UnityEngine;

public class ChaseState : IEnemyState
{
    public void Enter(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isRunning", true);
        enemy.agent.speed = 6f; // Ускоряемся
    }

    public void UpdateState(ShrekTzNetology enemy)
    {
        if (!enemy.CanSeePlayer())
        {
            // Потеряли из виду -> идем искать
            enemy.ChangeState(new SearchState());
            return;
        }

        float distance = Vector3.Distance(enemy.transform.position, enemy.player.position);

        if (distance <= enemy.meleeRange)
        {
            enemy.ChangeState(new MeleeState());
        }
        else if (distance <= enemy.attackRange)
        {
            enemy.ChangeState(new ShootState());
        }
        else
        {
            enemy.agent.SetDestination(enemy.player.position);
        }
    }

    public void Exit(ShrekTzNetology enemy)
    {
        enemy.animator.SetBool("isRunning", false);
        enemy.agent.speed = 3.5f; // Возвращаем скорость патруля
    }
}