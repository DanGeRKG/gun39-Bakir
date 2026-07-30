using UnityEngine;

public class SpeedBoost : MonoBehaviour
{
    [SerializeField] private float boostForce = 20f;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody != null)
        {
            collision.rigidbody.AddForce(transform.forward * boostForce, ForceMode.Impulse);
        }
    }
}