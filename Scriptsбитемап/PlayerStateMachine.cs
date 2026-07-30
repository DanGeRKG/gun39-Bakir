using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI; 

public class PlayerStateMachine : MonoBehaviour
{
    public Rigidbody2D rb { get; private set; }
    public Animator animator { get; private set; }

    public Vector2 MovementInput { get; private set; }
    public float moveSpeed = 5f;

    public GameObject fireballPrefab;
    public Transform firePoint;

    [Header("Cooldown Settings")]
    public Image cooldownImage; 
    public float cooldownTime = 5f; 
    private float currentCooldown = 0f; 

    public PlayerState CurrentState { get; private set; }
    public PlayerIdleState IdleState { get; private set; }
    public PlayerMovingState MovingState { get; private set; }
    public PlayerHitState HitState { get; private set; }
    public PlayerShootState ShootState { get; private set; }

    public PlayerStunnedState StunnedState { get; private set; } 

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        IdleState = new PlayerIdleState(this);
        MovingState = new PlayerMovingState(this);
        HitState = new PlayerHitState(this);
        ShootState = new PlayerShootState(this);

        StunnedState = new PlayerStunnedState(this); 
    }

    [Header("Melee Attack Settings")]
    public Transform attackPoint; 
    public float attackRange = 0.5f; 
    public float punchDamage = 10f; 

    private void Start()
    {
        ChangeState(IdleState);
        if (cooldownImage != null) cooldownImage.fillAmount = 0f;
    }

    private void Update()
    {
        CurrentState?.LogicUpdate();

        if (currentCooldown > 0)
        {
            currentCooldown -= Time.deltaTime; 

            if (cooldownImage != null)
            {
                cooldownImage.fillAmount = currentCooldown / cooldownTime;
            }
        }
    }

    private void FixedUpdate()
    {
        CurrentState?.PhysicsUpdate();
    }

    public void ChangeState(PlayerState newState)
    {
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState?.Enter();
    }

    public void OnMove(InputValue value)
    {
        MovementInput = value.Get<Vector2>();
    }

    public void OnAttack(InputValue value)
    {
        if (value.isPressed && CurrentState != HitState && CurrentState != ShootState)
        {
            ChangeState(HitState);
        }
    }

    public void OnShoot(InputValue value)
    {
        if (value.isPressed && CurrentState != HitState && CurrentState != ShootState && currentCooldown <= 0f)
        {
            ChangeState(ShootState);

            currentCooldown = cooldownTime;

            if (cooldownImage != null) cooldownImage.fillAmount = 1f;
        }
    }
}