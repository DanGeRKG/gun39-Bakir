using System;
using Zenject;
using UniRx;

public class HUDPresenter : Zenject.IInitializable, IDisposable
{
    private readonly PlayerModel _model;
    private readonly HUDView _view;
    private readonly CompositeDisposable _disposables = new CompositeDisposable();

    public HUDPresenter(PlayerModel model, HUDView view)
    {
        _model = model;
        _view = view;
    }

    public void Initialize()
    {
        _model.Score
            .Subscribe(score => _view.UpdateScore(score))
            .AddTo(_disposables);

        _model.Health
            .Subscribe(health =>
            {
                if (health <= 0)
                {
                    _view.ShowGameOver();
                }
            })
            .AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}