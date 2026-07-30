using UnityEngine;

public class TrapKnockback : MonoBehaviour
{
    [SerializeField] private float knockbackForce = 15f;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody != null)
        {
            Vector3 pushDirection = collision.transform.position - transform.position;

            pushDirection.y = 0;

            collision.rigidbody.AddForce(pushDirection.normalized * knockbackForce, ForceMode.Impulse);
        }
    }
}