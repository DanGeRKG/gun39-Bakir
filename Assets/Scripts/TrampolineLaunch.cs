using UnityEngine;

public class TrampolineLaunch : MonoBehaviour
{
    [SerializeField] private float launchForce = 25f; 

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.rigidbody != null)
        {
            collision.rigidbody.AddForce(Vector3.up * launchForce, ForceMode.Impulse);
        }
    }
}