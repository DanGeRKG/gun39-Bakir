using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class RobotVacuumController : MonoBehaviour
{
    [Header("Скорость")]
    public float moveSpeed = 2f;
    public float rotateSpeed = 120f;

    [Header("Поиск мусора")]
    public float radarRadius = 5f;    
    public LayerMask trashLayer;     

    [Header("Датчики (Стены)")]
    public float rayDistance = 1.5f;
    public float rayHeight = 0.3f;    
    public LayerMask obstacleLayer;

    [Header("Поведение и Хаос")]
    public float randomTurnInterval = 1.5f;
    [Range(0f, 1f)]
    public float randomTurnChance = 0.8f;

    [Header("Отступление (Задний ход)")]
    public float reverseDuration = 1.5f;
    public float reverseSpeed = 1.5f;

    [Header("Звук")]
    public AudioClip moveSound;
    public AudioClip collisionSound;

    private Rigidbody rb;
    private AudioSource audioSource;
    private float randomTimer;
    private int currentTurnDirection = 1;

    private bool isReversing = false;
    private float reverseTimer = 0f;
    private Transform targetTrash;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        if (moveSound != null)
        {
            audioSource.clip = moveSound;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    void FixedUpdate()
    {
        if (isReversing)
        {
            MoveBackward();
            Turn(currentTurnDirection);
            reverseTimer -= Time.deltaTime;

            if (reverseTimer <= 0)
            {
                isReversing = false;
                currentTurnDirection = Random.value > 0.5f ? 1 : -1;
            }
            return;
        }

        FindClosestTrash();

        if (targetTrash != null && IsPathToTrashClear())
        {
            MoveTowardsTrash();
            return; 
        }

        randomTimer += Time.deltaTime;

        bool frontBlocked = CheckObstacle(transform.forward);
        bool leftBlocked = CheckObstacle(Quaternion.Euler(0, -45, 0) * transform.forward);
        bool rightBlocked = CheckObstacle(Quaternion.Euler(0, 45, 0) * transform.forward);

        if (frontBlocked && leftBlocked && rightBlocked)
        {
            isReversing = true;
            reverseTimer = reverseDuration;
            return;
        }


        if (frontBlocked)
        {
            if (leftBlocked && !rightBlocked)
                currentTurnDirection = 1;
            else if (!leftBlocked && rightBlocked)
                currentTurnDirection = -1;

            Turn(currentTurnDirection);
            return;
        }

        if (randomTimer >= randomTurnInterval)
        {
            randomTimer = 0f;
            if (Random.value < randomTurnChance)
            {
                currentTurnDirection = Random.value > 0.5f ? 1 : -1;
                Turn(currentTurnDirection);
                return;
            }
        }

        MoveForward();
    }

    void FindClosestTrash()
    {
        Collider[] trashes = Physics.OverlapSphere(transform.position, radarRadius, trashLayer);
        float minDistance = Mathf.Infinity;
        targetTrash = null;

        foreach (Collider trash in trashes)
        {
            float distanceToTrash = Vector3.Distance(transform.position, trash.transform.position);
            if (distanceToTrash < minDistance)
            {
                minDistance = distanceToTrash;
                targetTrash = trash.transform;
            }
        }
    }

    bool IsPathToTrashClear()
    {
        Vector3 directionToTrash = (targetTrash.position - transform.position).normalized;
        float distanceToTrash = Vector3.Distance(transform.position, targetTrash.position);

        Vector3 origin = transform.position + Vector3.up * rayHeight;
        bool hitObstacle = Physics.Raycast(origin, directionToTrash, distanceToTrash, obstacleLayer);

        Debug.DrawRay(origin, directionToTrash * distanceToTrash, hitObstacle ? Color.red : Color.cyan);

        return !hitObstacle; 
    }

    void MoveTowardsTrash()
    {
        Vector3 direction = (targetTrash.position - transform.position).normalized;
        direction.y = 0; 

        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            rb.MoveRotation(Quaternion.RotateTowards(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime));
        }

        MoveForward();
    }


    bool CheckObstacle(Vector3 direction)
    {
        Vector3 origin = transform.position + Vector3.up * rayHeight;
        bool hasHit = Physics.Raycast(origin, direction, rayDistance, obstacleLayer);

        Debug.DrawRay(origin, direction * rayDistance, hasHit ? Color.red : Color.green);
        return hasHit;
    }

    void MoveForward()
    {
        Vector3 newPos = rb.position + transform.forward * moveSpeed * Time.deltaTime;
        rb.MovePosition(newPos);
    }

    void MoveBackward()
    {
        Vector3 newPos = rb.position - transform.forward * reverseSpeed * Time.deltaTime;
        rb.MovePosition(newPos);
    }

    void Turn(int direction)
    {
        Quaternion delta = Quaternion.Euler(0, direction * rotateSpeed * Time.deltaTime, 0);
        rb.MoveRotation(rb.rotation * delta);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collisionSound != null)
            audioSource.PlayOneShot(collisionSound);
    }
}