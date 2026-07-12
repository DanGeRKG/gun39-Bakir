using UnityEngine;

public class CollectorIdleState : ICollectorState
{
    private float _timer;

    public void Enter(ShrekCollectorAI ai)
    {
        ai.animator.SetBool("isWalking", false);
        ai.agent.isStopped = true;
        _timer = 5f; 
    }

    public void UpdateState(ShrekCollectorAI ai)
    {
        _timer -= Time.deltaTime;

        if (_timer <= 0f)
        {
            ai.ChangeState(new CollectorSearchState());
        }
    }

    public void Exit(ShrekCollectorAI ai) { }
}