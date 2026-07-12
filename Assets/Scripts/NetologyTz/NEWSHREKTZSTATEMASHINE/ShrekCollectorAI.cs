using UnityEngine;
using UnityEngine.AI;

public class ShrekCollectorAI : MonoBehaviour
{
    [Header("Компоненты")]
    public NavMeshAgent agent;
    public Animator animator;

    [Header("Настройки поиска")]
    public float searchRadius = 5f; 
    public LayerMask collectibleMask; 

    [HideInInspector] public CollectibleCube targetCube;
    private ICollectorState _currentState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        ChangeState(new CollectorIdleState());
    }

    void Update()
    {
        if (_currentState != null)
        {
            _currentState.UpdateState(this);
        }
    }

    public void ChangeState(ICollectorState newState)
    {
        if (_currentState != null) _currentState.Exit(this);
        _currentState = newState;
        _currentState.Enter(this);
    }

    public bool ScanForCollectibles()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, collectibleMask);
        foreach (var hit in hits)
        {
            CollectibleCube cube = hit.GetComponent<CollectibleCube>();
            if (cube != null && cube.isAvailable)
            {
                targetCube = cube;
                return true; 
            }
        }
        targetCube = null;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
}