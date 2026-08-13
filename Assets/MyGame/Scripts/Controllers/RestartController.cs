using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RestartController : MonoBehaviour
{
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private Slider _restartBar;

    private InputAction _restartAction;
    private InputAction _restartHoldAction;

    private void Awake()
    {
        var actionMap = _inputActions.FindActionMap("Player");
        _restartAction = actionMap.FindAction("Restart");
    }

    private void OnEnable()
    {
        _restartAction.Enable();
        _restartAction.performed += OnRestartTriggered;
    }

    private void OnDisable()
    {
        _restartAction.performed -= OnRestartTriggered;
        _restartAction.Disable();
    }

    private void Update()
    {
        _restartBar.value = _restartAction.IsPressed() ? _restartAction.GetTimeoutCompletionPercentage() : 0f;
    }

    private void OnRestartTriggered(InputAction.CallbackContext context)
    {
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
}