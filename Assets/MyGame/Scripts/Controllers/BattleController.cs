using UnityEngine;
using UnityEngine.InputSystem;

public class BattleController : MonoBehaviour
{
    [SerializeField] private InputActionAsset _inputActions;

    private InputAction _confirmAction;
    private InputAction _cancelAction;

    private IGameplayCommand _currentCommand;

    public static BattleController Instance { get; private set; }

    [SerializeField] private Battlefield _battlefield;

    private void Awake()
    {
        Instance = this;

        var actionMap = _inputActions.FindActionMap("Player");
        _confirmAction = actionMap.FindAction("Confirm");
        _cancelAction = actionMap.FindAction("Cancel");

        SetCommand(new CheckersCommand(_battlefield));
    }

    private void Start()
    {
        ((CheckersCommand)_currentCommand).HighlightMandatoryUnits();
    }
    private void OnEnable()
    {
        _confirmAction.Enable();
        _cancelAction.Enable();

        _cancelAction.performed += OnCancelPerformed;
    }

    private void OnDisable()
    {
        _cancelAction.performed -= OnCancelPerformed;

        _confirmAction.Disable();
        _cancelAction.Disable();
    }

    public void SetCommand(IGameplayCommand command)
    {
        _currentCommand = command;
    }

    public void HandleCellInteraction(Cell cell)
    {
        _currentCommand?.Interact(cell);
    }

    private void OnCancelPerformed(InputAction.CallbackContext context)
    {
        _currentCommand?.Cancel();
    }
}