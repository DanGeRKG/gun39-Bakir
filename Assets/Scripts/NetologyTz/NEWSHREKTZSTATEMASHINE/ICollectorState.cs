public interface ICollectorState
{
    void Enter(ShrekCollectorAI ai);
    void UpdateState(ShrekCollectorAI ai);
    void Exit(ShrekCollectorAI ai);
}