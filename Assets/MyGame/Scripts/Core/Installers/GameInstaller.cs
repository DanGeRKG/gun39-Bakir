using MyGame.Core;
using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
    [Header("Главные сервисы сцены")]
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private EnemyManager _enemyManager;

    [Header("Менеджеры")]
    [SerializeField] private GameStateManager _gameStateManager;

    public override void InstallBindings()
    {
        Container.BindInstance(_playerController);
        Container.BindInstance(_enemyManager);
        Container.BindInstance(_gameStateManager);
        Container.Bind<InputReader>().FromComponentInHierarchy().AsSingle();
    }
}