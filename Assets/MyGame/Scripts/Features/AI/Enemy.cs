using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Zenject;
using MyGame.Optimization;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class Enemy : MonoBehaviour
{
    public enum AIState { Patrol, Wait, Chase, Shoot, Search, Melee }
    public AIState currentState;

    [Header("Тип Врага")]
    public bool isMeleeOnly = false;

    [Header("Настройки передвижения (NavMesh)")]
    public float walkSpeed = 1.5f;
    public float runSpeed = 5f;
    public Transform[] waypoints;
    private int currentWaypoint = 0;

    [Header("Настройки зрения и дистанций")]
    public float viewRadius = 20f;
    public float viewAngle = 70f;
    public float shootDistance = 10f;
    public float meleeDistance = 2.5f;
    public LayerMask obstacleMask;
    public LayerMask playerMask;

    [Header("Настройки времени и стрельбы")]
    public float waitTime = 4f;
    public float searchTime = 5f;
    public float attackCooldown = 1.5f;
    public int minBurst = 3;
    public int maxBurst = 7;
    public float burstFireRate = 0.15f;

    [Tooltip("Насколько Шрек косой (0 - снайпер, 2 - очень косой)")]
    public float shootSpread = 1.5f;

    [Header("Настройки урона (Damage)")]
    public float minShootDamage = 5f;
    public float maxShootDamage = 12f;
    public float meleeDamage = 30f;

    [Header("Ссылки и Здоровье")]
    public GameObject rifleObject;
    public float health = 150f;
    private bool isDead = false;

    [Header("Эффекты стрельбы")]
    public Transform firePoint;
    public GameObject muzzleFlashPrefab;
    public GameObject tracerPrefab;

    [Header("Звуки")]
    public AudioClip[] footstepSounds;
    public AudioClip shootSound;
    public AudioClip meleeSound;
    public AudioClip deathSound;
    private AudioSource audioSource;
    private float stepTimer = 0f;

    private Animator anim;
    private NavMeshAgent agent;
    private Transform player;
    private PlayerController playerController;

    [Inject] private EnemyManager _enemyManager;

    private float timer = 0f;
    private float attackTimer = 0f;
    private Vector3 lastKnownPlayerPos;
    private bool isShootingBurst = false;
    private bool isMeleeAttacking = false;
    private int currentAnimHash = 0;

    private static readonly int ANIM_WALK = Animator.StringToHash("Walking");
    private static readonly int ANIM_DANCE = Animator.StringToHash("Silly Dancing");
    private static readonly int ANIM_WALK_RIFLE = Animator.StringToHash("Walk With Rifle");
    private static readonly int ANIM_RUN = Animator.StringToHash("Run");
    private static readonly int ANIM_AIM = Animator.StringToHash("Rifle Idle");
    private static readonly int ANIM_SHOOT = Animator.StringToHash("Gunplay");
    private static readonly int ANIM_MELEE = Animator.StringToHash("Rifle Punch");
    private static readonly int ANIM_DEATH = Animator.StringToHash("Death");

    [Inject]
    public void Construct(PlayerController pc)
    {
        playerController = pc;
        if (playerController != null) player = playerController.transform;
    }

    void Start()
    {
        anim = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();

        if (playerController == null)
        {
            playerController = Object.FindAnyObjectByType<PlayerController>();
            if (playerController != null) player = playerController.transform;
        }

        if (_enemyManager == null)
        {
            _enemyManager = Object.FindAnyObjectByType<EnemyManager>();
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.maxDistance = 30f;

        currentState = AIState.Patrol;
        if (rifleObject != null) rifleObject.SetActive(!isMeleeOnly);

        if (_enemyManager != null)
        {
            _enemyManager.RegisterEnemy(this);
        }

        ChangeAnimation(ANIM_WALK);
    }

    void Update()
    {
        if (player == null || isDead) return;

        if (playerController != null && playerController.isDead)
        {
            if (agent != null && agent.enabled) agent.isStopped = true;
            if (rifleObject != null) rifleObject.SetActive(false);
            ChangeAnimation(ANIM_DANCE);
            return;
        }

        switch (currentState)
        {
            case AIState.Patrol: PatrolLogic(); break;
            case AIState.Wait: WaitLogic(); break;
            case AIState.Chase: ChaseLogic(); break;
            case AIState.Shoot: ShootLogic(); break;
            case AIState.Search: SearchLogic(); break;
            case AIState.Melee: MeleeLogic(); break;
        }

        CheckPlayerVisibility();
        HandleFootsteps();
    }

    void ChangeAnimation(int newAnimHash, float crossfadeTime = 0.2f)
    {
        if (currentAnimHash == newAnimHash) return;
        if (anim != null) anim.CrossFadeInFixedTime(newAnimHash, crossfadeTime);
        currentAnimHash = newAnimHash;
    }

    void HandleFootsteps()
    {
        if (agent != null && agent.enabled && agent.velocity.magnitude > 0.1f && footstepSounds.Length > 0)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0)
            {
                audioSource.PlayOneShot(footstepSounds[Random.Range(0, footstepSounds.Length)], 0.5f);
                stepTimer = (currentState == AIState.Chase || currentState == AIState.Search) ? 0.35f : 0.6f;
            }
        }
    }

    void PatrolLogic()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            if (agent != null && agent.enabled) agent.isStopped = true;
            ChangeAnimation(ANIM_DANCE);
            return;
        }

        agent.isStopped = false;
        agent.speed = walkSpeed;
        if (rifleObject != null) rifleObject.SetActive(false);

        ChangeAnimation(ANIM_WALK);
        agent.SetDestination(waypoints[currentWaypoint].position);

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentState = AIState.Wait;
            timer = 0f;
        }
    }

    void WaitLogic()
    {
        if (agent != null && agent.enabled) agent.isStopped = true;
        ChangeAnimation(ANIM_DANCE);

        timer += Time.deltaTime;
        if (timer >= waitTime)
        {
            if (waypoints != null && waypoints.Length > 0)
            {
                currentWaypoint = (currentWaypoint + 1) % waypoints.Length;
                currentState = AIState.Patrol;
            }
        }
    }

    void ChaseLogic()
    {
        if (agent != null && agent.enabled)
        {
            agent.isStopped = false;
            agent.speed = runSpeed;
            agent.SetDestination(player.position);
        }

        if (rifleObject != null) rifleObject.SetActive(!isMeleeOnly);

        ChangeAnimation(ANIM_RUN);

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= meleeDistance)
        {
            currentState = AIState.Melee;
        }
        else if (!isMeleeOnly && dist <= shootDistance)
        {
            currentState = AIState.Shoot;
        }
    }

    void ShootLogic()
    {
        if (isMeleeOnly)
        {
            currentState = AIState.Chase;
            return;
        }

        if (agent != null && agent.enabled) agent.isStopped = true;

        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);
        }

        if (!isShootingBurst && !isMeleeAttacking)
        {
            ChangeAnimation(ANIM_AIM);

            attackTimer += Time.deltaTime;
            if (attackTimer >= attackCooldown)
            {
                StartCoroutine(ShootBurst());
                attackTimer = 0f;
            }
        }

        float dist = Vector3.Distance(transform.position, player.position);
        if (!isShootingBurst)
        {
            if (dist <= meleeDistance) currentState = AIState.Melee;
            else if (dist > shootDistance + 1f) currentState = AIState.Chase;
        }
    }

    IEnumerator ShootBurst()
    {
        isShootingBurst = true;
        int burstCount = Random.Range(minBurst, maxBurst + 1);

        for (int i = 0; i < burstCount; i++)
        {
            if (playerController != null && playerController.isDead) break;

            ChangeAnimation(ANIM_SHOOT, 0.05f);
            if (shootSound != null) audioSource.PlayOneShot(shootSound);

            if (muzzleFlashPrefab != null && firePoint != null)
            {
                ObjectPool.Instance.Spawn(muzzleFlashPrefab, firePoint.position, firePoint.rotation);
            }

            if (firePoint != null)
            {
                Vector3 targetPos = player.position + Vector3.up * 1f;
                Vector3 dirToTarget = (targetPos - firePoint.position).normalized;

                dirToTarget.x += Random.Range(-shootSpread, shootSpread) * 0.1f;
                dirToTarget.y += Random.Range(-shootSpread, shootSpread) * 0.1f;
                dirToTarget.z += Random.Range(-shootSpread, shootSpread) * 0.1f;
                dirToTarget = dirToTarget.normalized;

                Vector3 tracerEndPos = firePoint.position + dirToTarget * shootDistance;
                LayerMask combinedMask = obstacleMask | playerMask;

                if (Physics.Raycast(firePoint.position, dirToTarget, out RaycastHit hit, shootDistance, combinedMask))
                {
                    tracerEndPos = hit.point;

                    if (((1 << hit.collider.gameObject.layer) & playerMask) != 0 || hit.collider.CompareTag("Player"))
                    {
                        float damage = Random.Range(minShootDamage, maxShootDamage);
                        if (playerController != null) playerController.TakeDamage(damage);
                    }
                }

                if (tracerPrefab != null)
                {
                    GameObject tracer = ObjectPool.Instance.Spawn(tracerPrefab, firePoint.position, Quaternion.identity);
                    if (tracer != null)
                    {
                        LineRenderer lr = tracer.GetComponent<LineRenderer>();
                        if (lr != null)
                        {
                            lr.SetPosition(0, firePoint.position);
                            lr.SetPosition(1, tracerEndPos);
                        }
                    }
                }
            }

            yield return new WaitForSeconds(burstFireRate);
        }

        ChangeAnimation(ANIM_AIM);
        isShootingBurst = false;
    }

    void SearchLogic()
    {
        if (agent != null && agent.enabled)
        {
            agent.isStopped = false;
            agent.speed = runSpeed;
            agent.SetDestination(lastKnownPlayerPos);
        }

        if (rifleObject != null) rifleObject.SetActive(!isMeleeOnly);

        if (!agent.pathPending && agent.remainingDistance < 1f)
        {
            if (agent != null && agent.enabled) agent.isStopped = true;
            ChangeAnimation(ANIM_DANCE);

            timer += Time.deltaTime;
            if (timer >= searchTime)
            {
                currentState = AIState.Patrol;
                timer = 0f;
            }
        }
        else
        {
            ChangeAnimation(ANIM_RUN);
        }
    }

    void MeleeLogic()
    {
        if (agent != null && agent.enabled) agent.isStopped = true;

        Vector3 dir = (player.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
        }

        if (!isMeleeAttacking)
        {
            attackTimer += Time.deltaTime;
            if (attackTimer >= attackCooldown * 0.8f)
            {
                StartCoroutine(MeleeAttackRoutine());
                attackTimer = 0f;
            }
            else
            {
                ChangeAnimation(isMeleeOnly ? ANIM_RUN : ANIM_AIM);
            }
        }

        if (!isMeleeAttacking && Vector3.Distance(transform.position, player.position) > meleeDistance + 1f)
        {
            currentState = AIState.Chase;
        }
    }

    IEnumerator MeleeAttackRoutine()
    {
        isMeleeAttacking = true;
        ChangeAnimation(ANIM_MELEE, 0.1f);

        yield return new WaitForSeconds(0.15f);

        if (Vector3.Distance(transform.position, player.position) <= meleeDistance + 1f)
        {
            if (meleeSound != null) audioSource.PlayOneShot(meleeSound);

            if (playerController != null)
            {
                playerController.TakeDamage(meleeDamage);
                playerController.StartCameraShake(0.4f, 0.5f);
            }
        }

        yield return new WaitForSeconds(0.85f);
        isMeleeAttacking = false;
    }

    void CheckPlayerVisibility()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        Vector3 dirToPlayer = (player.position - transform.position).normalized;
        bool canSeePlayer = false;

        if (distanceToPlayer <= viewRadius && Vector3.Angle(transform.forward, dirToPlayer) <= viewAngle)
        {
            Vector3 rayStart = transform.position + Vector3.up * 1.5f + dirToPlayer * 0.6f;
            if (!Physics.Raycast(rayStart, dirToPlayer, distanceToPlayer, obstacleMask))
            {
                canSeePlayer = true;
            }
        }

        if (canSeePlayer)
        {
            lastKnownPlayerPos = player.position;

            if (distanceToPlayer <= meleeDistance) currentState = AIState.Melee;
            else if (!isMeleeOnly && currentState != AIState.Shoot && currentState != AIState.Melee) currentState = AIState.Chase;
            else if (isMeleeOnly && currentState != AIState.Melee) currentState = AIState.Chase;
        }
        else if (currentState == AIState.Chase || currentState == AIState.Shoot || currentState == AIState.Melee)
        {
            currentState = AIState.Search;
            timer = 0f;
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        health -= amount;

        if (health > 0 && (currentState == AIState.Patrol || currentState == AIState.Wait))
        {
            if (player != null)
            {
                lastKnownPlayerPos = player.position;
            }
            currentState = AIState.Search;
            timer = 0f;
        }

        if (health <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        isDead = true;

        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (rifleObject != null) rifleObject.SetActive(false);

        if (_enemyManager != null)
        {
            _enemyManager.UnregisterEnemy(this);
        }

        if (deathSound != null)
        {
            GameObject a = new GameObject("DeathSound");
            a.transform.position = transform.position;
            AudioSource s = a.AddComponent<AudioSource>();
            s.clip = deathSound;
            s.spatialBlend = 1f;
            s.Play();
            Destroy(a, deathSound.length);
        }

        if (anim != null)
        {
            anim.applyRootMotion = false;
            ChangeAnimation(ANIM_DEATH, 0.1f);
        }

        Destroy(gameObject, 5f);
    }
}