using UnityEngine;

public class HealthBonus : MonoBehaviour
{
    private Vector3 _startPosition;
    private float _moveDistance = 1f; 
    private float _speed = 1f;       

    private void Start()
    {
        _startPosition = transform.position;
    }

    private void Update()
    {
        float newY = _startPosition.y + Mathf.PingPong(Time.time * _speed, _moveDistance);

        transform.position = new Vector3(_startPosition.x, newY, _startPosition.z);
    }
}