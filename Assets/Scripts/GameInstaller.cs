using System.ComponentModel;
using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
    [Header("Главные сервисы сцены")]
    public PlayerController playerController;
    public EnemyManager enemyManager;

    public override void InstallBindings()
    {
        Container.Bind<PlayerController>().FromInstance(playerController).AsSingle();

        Container.Bind<EnemyManager>().FromInstance(enemyManager).AsSingle();
    }
}