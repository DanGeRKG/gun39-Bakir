using UnityEngine;
using UnityEngine.AI;

public class ShrekTzNetology : MonoBehaviour
{
    [Header("Компоненты")]
    public NavMeshAgent agent;
    public Animator animator;
    public Transform player;

    [Header("Настройки ИИ")]
    public Transform[] patrolPoints;
    public float visionRange = 15f;
    public float fieldOfView = 60f;
    public float attackRange = 10f;
    public float meleeRange = 2f;
    public LayerMask obstacleMask;

    [HideInInspector] public Vector3 lastKnownPlayerPos;

    private IEnemyState _currentState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        ChangeState(new PatrolState());
    }

    void Update()
    {
        if (_currentState != null)
        {
            _currentState.UpdateState(this);
        }
    }

    public void ChangeState(IEnemyState newState)
    {
        if (_currentState != null)
        {
            _currentState.Exit(this); 
        }

        _currentState = newState;
        _currentState.Enter(this);    
    }

    public bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 dirToPlayer = (player.position - transform.position).normalized;
        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= visionRange)
        {
            float angle = Vector3.Angle(transform.forward, dirToPlayer);
            if (angle <= fieldOfView / 2f)
            {
                if (!Physics.Raycast(transform.position + Vector3.up, dirToPlayer, distance, obstacleMask))
                {
                    lastKnownPlayerPos = player.position; 
                    return true;
                }
            }
        }
        return false;
    }
}