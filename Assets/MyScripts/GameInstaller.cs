using UnityEngine;
using Zenject;
using Entities;

public class GameInstaller : MonoInstaller
{
    [Header("Prefabs")]
    [SerializeField] private GameObject unitPrefab;
    [SerializeField] private GameObject enemyPrefab; 

    public override void InstallBindings()
    {
        Container.BindMemoryPool<CharacterEntity, UnitPool>()
            .WithInitialSize(20)
            .FromComponentInNewPrefab(unitPrefab)
            .UnderTransformGroup("UnitsPool");

        Container.BindMemoryPool<CharacterEntity, EnemyPool>()
            .WithInitialSize(20)
            .FromComponentInNewPrefab(enemyPrefab)
            .UnderTransformGroup("EnemiesPool");
    }
}

public class UnitPool : MonoMemoryPool<Vector3, CharacterEntity>
{
    protected override void Reinitialize(Vector3 position, CharacterEntity unit)
    {
        unit.transform.position = position;
        var rb = unit.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        unit.gameObject.SetActive(true);
    }
}

public class EnemyPool : MonoMemoryPool<Vector3, CharacterEntity>
{
    protected override void Reinitialize(Vector3 position, CharacterEntity enemy)
    {
        enemy.transform.position = position;
        var rb = enemy.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        enemy.gameObject.SetActive(true);
    }
}