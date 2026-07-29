using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    // Паттерн Singleton для мгновенного доступа из любого скрипта (без тяжелого поиска)
    public static EnemyManager Instance { get; private set; }

    public List<Enemy> enemies = new List<Enemy>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject); 
        }
    }

    public void RegisterEnemy(Enemy enemy)
    {
        if (!enemies.Contains(enemy))
        {
            enemies.Add(enemy);
        }
    }

    public void UnregisterEnemy(Enemy enemy)
    {
        if (enemies.Contains(enemy))
        {
            enemies.Remove(enemy);
        }
    }

    public Transform GetClosestEnemy(Transform playerPosition)
    {
        enemies.RemoveAll(item => item == null);

        Transform closest = null;
        float minDistanceSqr = Mathf.Infinity;

        foreach (Enemy enemy in enemies)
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