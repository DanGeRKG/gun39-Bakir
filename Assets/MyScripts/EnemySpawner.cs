using UnityEngine;
using Zenject;
using Entities;

public class EnemySpawner : MonoBehaviour
{
    private EnemyPool pool;

    [Inject]
    public void Construct(EnemyPool pool)
    {
        this.pool = pool;
    }

    private void Start()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector3 randomOffset = new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f));
            Vector3 spawnPosition = transform.position + randomOffset;

            pool.Spawn(spawnPosition);
        }
    }
}