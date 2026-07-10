using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public List<Enemy> enemies = new List<Enemy>();

    void Start()
    {
        Enemy[] foundEnemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        enemies.AddRange(foundEnemies);
    }

    public Transform GetClosestEnemy(Transform playerPosition)
    {
        Transform closest = null;
        float minDistance = Mathf.Infinity;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null) continue; 

            float distance = Vector3.Distance(playerPosition.position, enemy.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closest = enemy.transform;
            }
        }
        return closest;
    }
}