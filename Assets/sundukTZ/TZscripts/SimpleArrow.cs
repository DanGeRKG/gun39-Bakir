using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Netologia.TowerDefence; 

public class SimpleArrow : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    private Transform _target;
    private float _damage;

    public void Setup(Transform targetEnemy, float arrowDamage)
    {
        _target = targetEnemy;
        _damage = arrowDamage;
    }

    private void Update()
    {
        if (_target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 direction = (_target.position - transform.position).normalized;
        transform.position = Vector2.MoveTowards(transform.position, _target.position, speed * Time.deltaTime);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);

        if (Vector2.Distance(transform.position, _target.position) < 0.2f)
        {
            HitTarget();
        }
    }

    private void HitTarget()
    {
        if (_target != null)
        {
            Unit enemyUnit = _target.GetComponent<Unit>();
            if (enemyUnit != null)
            {
                enemyUnit.CurrentHealth -= _damage;
            }
        }

        Destroy(gameObject);
    }
}