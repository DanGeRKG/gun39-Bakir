using System;
using Zenject;
using UniRx;
using UnityEngine;

public class PlayerPresenter : Zenject.IInitializable, IDisposable
{
    private readonly PlayerModel _model;
    private readonly PlayerView _view;
    private readonly CompositeDisposable _disposables = new CompositeDisposable();

    private readonly float _speed = 15f;

    public PlayerPresenter(PlayerModel model, PlayerView view)
    {
        _model = model;
        _view = view;
    }

    public void Initialize()
    {
        _view.OnBonusCollected
            .Subscribe(_ =>
            {
                _model.AddScore(1);
                _model.Heal(20); 
            })
            .AddTo(_disposables);

        _view.OnTrapHit
            .Subscribe(damage => _model.TakeDamage(damage))
            .AddTo(_disposables);

        _model.Health
            .Subscribe(health => Debug.Log($"Текущее здоровье: {health}"))
            .AddTo(_disposables);

        Observable.EveryFixedUpdate()
            .Subscribe(_ => HandleMovement())
            .AddTo(_disposables);
    }

    private void HandleMovement()
    {
        float moveHorizontal = Input.GetAxis("Horizontal");
        float moveVertical = Input.GetAxis("Vertical");

        if (moveHorizontal != 0 || moveVertical != 0)
        {
            Vector3 movement = new Vector3(moveHorizontal, 0.0f, moveVertical);

            _view.Move(movement * _speed);
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}