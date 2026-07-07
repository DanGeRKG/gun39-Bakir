using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RobotVacuum2D : MonoBehaviour
{
    [Header("Настройки движения")]
    public float speed = 3f;
    public float rayDistance = 1f;  

    [Header("Настройки поиска мусора")]
    public float radarRadius = 5f;

    [Header("Слои")]
    public LayerMask obstacleLayer;
    public LayerMask trashLayer;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private Transform targetTrash;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        FindClosestTrash();

        if (targetTrash != null)
        {
            if (IsPathToTrashClear())
            {
                MoveTowardsTrash();
            }
            else
            {
                MoveForward();
                CheckObstacles();
            }
        }
        else
        {
            MoveForward();
            CheckObstacles();
        }

        CleanTrash();
    }

    bool IsPathToTrashClear()
    {
        Vector2 direction = (targetTrash.position - transform.position).normalized;

        float distanceToTrash = Vector2.Distance(transform.position, targetTrash.position);

        RaycastHit2D pathCheck = Physics2D.Raycast(transform.position, direction, distanceToTrash, obstacleLayer);

        Debug.DrawRay(transform.position, direction * distanceToTrash, Color.cyan);

        if (pathCheck.collider == null)
        {
            return true; 
        }

        return false;
    }

    void MoveTowardsTrash()
    {
        Vector2 direction = (targetTrash.position - transform.position).normalized;
        transform.up = direction;
        rb.velocity = transform.up * speed;
    }

    void FindClosestTrash()
    {
        Collider2D[] trashes = Physics2D.OverlapCircleAll(transform.position, radarRadius, trashLayer);
        float minDistance = Mathf.Infinity;
        targetTrash = null;

        foreach (Collider2D trash in trashes)
        {
            float distanceToTrash = Vector2.Distance(transform.position, trash.transform.position);
            if (distanceToTrash < minDistance)
            {
                minDistance = distanceToTrash;
                targetTrash = trash.transform;
            }
        }
    }

    void MoveForward()
    {
        rb.velocity = transform.up * speed;
    }

    void CheckObstacles()
    {
        RaycastHit2D hitFront = Physics2D.Raycast(transform.position, transform.up, rayDistance, obstacleLayer);
        RaycastHit2D hitLeft = Physics2D.Raycast(transform.position, -transform.right, rayDistance, obstacleLayer);
        RaycastHit2D hitRight = Physics2D.Raycast(transform.position, transform.right, rayDistance, obstacleLayer);

        Debug.DrawRay(transform.position, transform.up * rayDistance, Color.green);
        Debug.DrawRay(transform.position, -transform.right * rayDistance, Color.green);
        Debug.DrawRay(transform.position, transform.right * rayDistance, Color.green);

        if (hitFront.collider != null)
        {
            TurnRandomly();
        }
        else if (hitLeft.collider != null)
        {
            transform.Rotate(0, 0, -90f * Time.deltaTime);
        }
        else if (hitRight.collider != null)
        {
            transform.Rotate(0, 0, 90f * Time.deltaTime);
        }
    }

    void TurnRandomly()
    {
        float randomAngle = Random.Range(90f, 180f);
        if (Random.value > 0.5f)
        {
            randomAngle = -randomAngle;
        }
        transform.Rotate(0, 0, randomAngle);
    }

    void CleanTrash()
    {
        Collider2D[] trashes = Physics2D.OverlapCircleAll(transform.position, 0.5f, trashLayer);
        foreach (Collider2D trash in trashes)
        {
            Destroy(trash.gameObject);
            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.Play();
            }
        }
    }
}