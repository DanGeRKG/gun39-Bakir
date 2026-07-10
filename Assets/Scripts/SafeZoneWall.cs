using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
public class SafeZoneWall : MonoBehaviour
{
    [Header("Сила защитного поля")]
    public float repelForce = 15f;

    void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerStay(Collider other)
    {
        if (other.GetComponent<Enemy>() != null)
        {
            NavMeshAgent agent = other.GetComponent<NavMeshAgent>();
            if (agent != null && agent.isActiveAndEnabled)
            {
                agent.ResetPath();
            }

            Vector3 pushDirection = other.transform.position - transform.position;
            pushDirection.y = 0; 
            pushDirection.Normalize();

            CharacterController cc = other.GetComponent<CharacterController>();
            Rigidbody rb = other.GetComponent<Rigidbody>();

            if (cc != null)
            {
                cc.Move(pushDirection * repelForce * Time.deltaTime);
            }
            else if (rb != null)
            {
                rb.AddForce(pushDirection * repelForce, ForceMode.Acceleration);
            }
            else
            {
                other.transform.position += pushDirection * repelForce * Time.deltaTime;
            }
        }
    }
}