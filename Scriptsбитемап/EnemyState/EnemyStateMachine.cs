using UnityEngine;

public class EnemyStateMachine : MonoBehaviour
{
    public Rigidbody2D rb { get; private set; }
    public Animator animator { get; private set; }

    [Header("Enemy Settings")]
    public float moveSpeed = 3f;
    public float attackRange = 1.2f;
    public float damage = 10f;

    [Header("Ranged Settings")]
    public bool isRanged = false; 
    public GameObject projectilePrefab; 
    public Transform firePoint; 

    public Transform player { get; private set; }

    public EnemyState CurrentState { get; private set; }

    public EnemyIdleState IdleState { get; private set; }
    public EnemyMovingState MovingState { get; private set; }
    public EnemyAttackState AttackState { get; private set; }
    public EnemyHittedState HittedState { get; private set; }
    public EnemyShootState ShootState { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        IdleState = new EnemyIdleState(this);
        MovingState = new EnemyMovingState(this);
        AttackState = new EnemyAttackState(this);
        HittedState = new EnemyHittedState(this);
        ShootState = new EnemyShootState(this);
    }

    private void Start()
    {
        ChangeState(IdleState);
    }

    private void Update()
    {
        CurrentState?.LogicUpdate();
    }

    private void FixedUpdate()
    {
        CurrentState?.PhysicsUpdate();
    }

    public void ChangeState(EnemyState newState)
    {
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState?.Enter();
    }
}