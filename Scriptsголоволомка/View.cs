using UnityEngine;
using System;
using UniRx;

public class PlayerView : MonoBehaviour
{
    public IObservable<Unit> OnBonusCollected => _onBonusCollected;
    private readonly Subject<Unit> _onBonusCollected = new Subject<Unit>();

    public IObservable<int> OnTrapHit => _onTrapHit;
    private readonly Subject<int> _onTrapHit = new Subject<int>();

    private Rigidbody _rb;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void Move(Vector3 force)
    {
        _rb.AddForce(force);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Bonus"))
        {
            _onBonusCollected.OnNext(Unit.Default);
            Destroy(other.gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Trap"))
        {
            _onTrapHit.OnNext(10); 
        }
    }
}