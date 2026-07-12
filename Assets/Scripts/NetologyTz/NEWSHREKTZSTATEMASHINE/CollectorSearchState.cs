using UnityEngine;
using UnityEngine.AI;

public class CollectorSearchState : ICollectorState
{
    private float _stuckTimer = 0f;

    public void Enter(ShrekCollectorAI ai)
    {
        ai.animator.SetBool("isWalking", true);
        ai.agent.isStopped = false;
        SetRandomDestination(ai);
    }

    public void UpdateState(ShrekCollectorAI ai)
    {
        if (ai.ScanForCollectibles())
        {
            ai.ChangeState(new CollectorCollectState());
            return;
        }

        _stuckTimer += Time.deltaTime;

        if ((!ai.agent.pathPending && ai.agent.remainingDistance <= ai.agent.stoppingDistance + 0.1f) || _stuckTimer > 3f)
        {
            SetRandomDestination(ai);
            _stuckTimer = 0f; 
        }
    }

    public void Exit(ShrekCollectorAI ai) { }

    private void SetRandomDestination(ShrekCollectorAI ai)
    {
        Vector3 randomDirection = Random.insideUnitSphere * 15f;
        randomDirection += ai.transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, 15f, NavMesh.AllAreas))
        {
            ai.agent.SetDestination(hit.position);
        }
    }
}