using System;
using System.IO;
using System.Xml.Serialization;
using UnityEngine;
using Zenject;
using UniRx;

public class SaveManager : Zenject.IInitializable, IDisposable
{
    private readonly PlayerModel _model;
    private readonly PlayerView _view;
    private readonly CompositeDisposable _disposables = new CompositeDisposable();

    private readonly string _savePath;

    public SaveManager(PlayerModel model, PlayerView view)
    {
        _model = model;
        _view = view;
        _savePath = Application.persistentDataPath + "/save.xml";
    }

    public void Initialize()
    {
        Observable.EveryUpdate()
            .Subscribe(_ => CheckInput())
            .AddTo(_disposables);
    }

    private void CheckInput()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveGame();
        }
        if (Input.GetKeyDown(KeyCode.F9))
        {
            LoadGame();
        }
    }

    private void SaveGame()
    {
        SaveData data = new SaveData
        {
            health = _model.Health.Value,
            score = _model.Score.Value,
            posX = _view.transform.position.x,
            posY = _view.transform.position.y,
            posZ = _view.transform.position.z
        };

        XmlSerializer serializer = new XmlSerializer(typeof(SaveData));
        using (FileStream stream = new FileStream(_savePath, FileMode.Create))
        {
            serializer.Serialize(stream, data);
        }

        Debug.Log($"<color=green>Игра сохранена в XML!</color> Путь: {_savePath}");
    }

    private void LoadGame()
    {
        if (!File.Exists(_savePath))
        {
            Debug.Log("<color=red>Файл сохранения не найден!</color>");
            return;
        }

        XmlSerializer serializer = new XmlSerializer(typeof(SaveData));
        using (FileStream stream = new FileStream(_savePath, FileMode.Open))
        {
            SaveData data = (SaveData)serializer.Deserialize(stream);

            _model.Health.Value = data.health;
            _model.Score.Value = data.score;

            Rigidbody rb = _view.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            _view.transform.position = new Vector3(data.posX, data.posY, data.posZ);
        }

        Debug.Log("<color=cyan>Игра успешно загружена!</color>");
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}