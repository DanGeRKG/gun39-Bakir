using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Barracks : MonoBehaviour
{
    [Header("Настройки спавна")]
    [SerializeField] private GameObject archerPrefab; // Префаб лучника
    [SerializeField] private Transform spawnPoint;    // Точка появления
    [SerializeField] private float spawnInterval = 5f; // Периодичность (в секундах)
    [SerializeField] private int maxArchers = 10;     // Ограничение спавна

    private float _spawnTimer;
    public static int CurrentArchersCount = 0; // Статичный счетчик для контроля лимита

    private void Update()
    {
        if (CurrentArchersCount >= maxArchers) return;

        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= spawnInterval)
        {
            SpawnArcher();
            _spawnTimer = 0f;
        }
    }

    private void SpawnArcher()
    {
        if (spawnPoint == null) spawnPoint = transform;
        Instantiate(archerPrefab, spawnPoint.position, Quaternion.identity);
        CurrentArchersCount++;
    }
}
