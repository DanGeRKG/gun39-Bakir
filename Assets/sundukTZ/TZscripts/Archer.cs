using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Archer : MonoBehaviour
{
    [Header("Характеристики")]
    [SerializeField] private float moveSpeed = 4f;     // Достаточно быстро
    [SerializeField] private float attackRange = 5f;    // Дистанция выстрела
    [SerializeField] private float attackCooldown = 1f; // Перезарядка
    [SerializeField] private float damage = 5f;         // Немного урона

    [Header("Ссылки")]
    [SerializeField] private GameObject arrowPrefab;    // Префаб стрелы
    [SerializeField] private Transform firePoint;       // Откуда вылетает стрела

    private Transform _targetEnemy;
    private float _cooldownTimer;
    private Rigidbody2D _rb;

    private void Start()
    {
        _rb = GetComponent<Rigidbody2D>();
        // Чтобы лучники не улетали от столкновений
        _rb.gravityScale = 0;
        _rb.freezeRotation = true;
    }

    private void Update()
    {
        FindClosestEnemy();

        if (_cooldownTimer > 0)
        {
            _cooldownTimer -= Time.deltaTime;
        }

        if (_targetEnemy != null)
        {
            float distance = Vector2.Distance(transform.position, _targetEnemy.position);

            if (distance > attackRange)
            {
                MoveTowards(_targetEnemy.position);
            }
            else
            {
                StopMoving();
                if (_cooldownTimer <= 0)
                {
                    Attack();
                }
            }
        }
        else
        {
            // Противников нет, стоим на месте
            StopMoving();
        }
    }

    private void FindClosestEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float closestDistance = Mathf.Infinity;
        Transform closestEnemy = null;

        foreach (GameObject enemy in enemies)
        {
            float distance = Vector2.Distance(transform.position, enemy.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = enemy.transform;
            }
        }

        _targetEnemy = closestEnemy;
    }

    private void MoveTowards(Vector2 targetPosition)
    {
        Vector2 direction = (targetPosition - (Vector2)transform.position).normalized;
        _rb.velocity = direction * moveSpeed;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (direction.x > 0.1f) sr.flipX = false;
            else if (direction.x < -0.1f) sr.flipX = true;
        }
    }

    private void StopMoving()
    {
        _rb.velocity = Vector2.zero;
    }

    private void Attack()
    {
        _cooldownTimer = attackCooldown;

        if (arrowPrefab != null)
        {
            GameObject arrowGo = Instantiate(arrowPrefab, transform.position, Quaternion.identity);

            SimpleArrow arrow = arrowGo.GetComponent<SimpleArrow>();
            if (arrow != null)
            {
                arrow.Setup(_targetEnemy, damage);
            }
        }
    }

    private void OnDestroy()
    {
        Barracks.CurrentArchersCount = Mathf.Max(0, Barracks.CurrentArchersCount - 1);
    }
}
