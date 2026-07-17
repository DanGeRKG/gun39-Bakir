using UnityEngine;

public class CollectorCollectState : ICollectorState
{
    private bool _isPunching = false;
    private float _punchTimer = 0f;

    public void Enter(ShrekCollectorAI ai)
    {
        ai.animator.SetBool("isWalking", true);
        ai.agent.isStopped = false;

        if (ai.targetCube != null)
        {
            ai.agent.SetDestination(ai.targetCube.transform.position);
            Debug.Log("Шрек: Иду к кубу!");
        }
    }

    public void UpdateState(ShrekCollectorAI ai)
    {
        if (ai.targetCube == null || !ai.targetCube.isAvailable)
        {
            ai.ChangeState(new CollectorIdleState());
            return;
        }

        if (!_isPunching)
        {
            ai.agent.SetDestination(ai.targetCube.transform.position);
            float distance = Vector3.Distance(ai.transform.position, ai.targetCube.transform.position);

            if (distance < 2.0f)
            {
                Debug.Log("Шрек: Подошел, готовлю удар!");
                _isPunching = true;
                ai.agent.isStopped = true;
                ai.animator.SetBool("isWalking", false);

                ai.transform.LookAt(new Vector3(ai.targetCube.transform.position.x, ai.transform.position.y, ai.targetCube.transform.position.z));

                ai.animator.SetTrigger("RiflePunch");
                _punchTimer = 1.5f;
            }
        }
        else
        {
            _punchTimer -= Time.deltaTime;

            if (_punchTimer <= 0.7f && ai.targetCube.isAvailable)
            {
                Debug.Log("Шрек: Удар кулаком!");
                ai.targetCube.Collect();
            }

            if (_punchTimer <= 0f)
            {
                ai.ChangeState(new CollectorIdleState());
            }
        }
    }

    public void Exit(ShrekCollectorAI ai) { ai.agent.isStopped = false; }
}