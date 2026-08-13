using UnityEngine;
using static Primitives;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private BattleController _battleController;

    public Team CurrentTeam { get; private set; }
    public GameStatus Status { get; private set; } = GameStatus.Idle;

    public static PlayerController Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        CurrentTeam = Team.White;
    }

    public bool CanInteract(Team unitTeam)
    {
        if (Status == GameStatus.Move)
            return false;
        
        return unitTeam == CurrentTeam;
    }

    public void SetStatus(GameStatus status)
    {
        Status = status;
    }

    public void SwitchTurn()
    {
        CurrentTeam = CurrentTeam == Team.White ? Team.Black : Team.White;
        SetStatus(GameStatus.Idle);
    }
}