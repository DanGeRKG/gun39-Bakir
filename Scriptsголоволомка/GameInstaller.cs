using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
    [SerializeField] private PlayerView playerViewPrefab;
    [SerializeField] private Transform spawnPoint;

    [SerializeField] private HUDView hudView;

    public override void InstallBindings()
    {
        Container.Bind<PlayerModel>().AsSingle();

        Container.Bind<PlayerView>()
                 .FromComponentInNewPrefab(playerViewPrefab)
                 .UnderTransform(spawnPoint)
                 .AsSingle();

        Container.BindInterfacesAndSelfTo<PlayerPresenter>().AsSingle();
        Container.Bind<CameraController>().FromComponentInHierarchy().AsSingle();

        Container.Bind<HUDView>().FromInstance(hudView).AsSingle();

        Container.BindInterfacesAndSelfTo<HUDPresenter>().AsSingle();
        Container.Bind<RadarView>().FromComponentInHierarchy().AsSingle();
        Container.BindInterfacesAndSelfTo<SaveManager>().AsSingle();
    }
}