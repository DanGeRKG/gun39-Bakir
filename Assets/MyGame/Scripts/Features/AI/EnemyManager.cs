using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    [SerializeField] private List<Enemy> _enemies = new List<Enemy>();

    public void RegisterEnemy(Enemy enemy)
    {
        if (enemy == null) return;

        if (!_enemies.Contains(enemy))
        {
            _enemies.Add(enemy);
        }
    }

    public void UnregisterEnemy(Enemy enemy)
    {
        if (enemy == null) return;

        if (_enemies.Contains(enemy))
        {
            _enemies.Remove(enemy);
        }
    }

    public Transform GetClosestEnemy(Transform playerPosition)
    {
        if (playerPosition == null) return null;

        _enemies.RemoveAll(item => item == null);

        Transform closest = null;
        float minDistanceSqr = Mathf.Infinity;

        foreach (Enemy enemy in _enemies)
        {
            if (enemy == null || enemy.health <= 0) continue;

            Vector3 directionToTarget = enemy.transform.position - playerPosition.position;
            float dSqrToTarget = directionToTarget.sqrMagnitude;

            if (dSqrToTarget < minDistanceSqr)
            {
                minDistanceSqr = dSqrToTarget;
                closest = enemy.transform;
            }
        }

        return closest;
    }
}