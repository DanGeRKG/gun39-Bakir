using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputReader : MonoBehaviour, PlayerControls.IPlayerActions
{
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }
    public bool IsJumpPressed { get; private set; }
    public bool IsShootPressed { get; private set; }
    public bool IsShootHeld { get; private set; }

    public bool IsSprinting => Input.GetKey(KeyCode.LeftShift);
    public bool IsCrouchPressed => Input.GetKeyDown(KeyCode.LeftControl);
    public bool IsCrouchHeld => Input.GetKey(KeyCode.LeftControl);
    public bool IsCrouchReleased => Input.GetKeyUp(KeyCode.LeftControl);
    public bool IsInteractPressed => Input.GetKeyDown(KeyCode.F);
    public bool IsMedkitPressed => Input.GetKeyDown(KeyCode.X);
    public bool IsLeanLeft => Input.GetKey(KeyCode.Q);
    public bool IsLeanRight => Input.GetKey(KeyCode.E);
    public bool IsAimHeld => Input.GetMouseButton(1);
    public float ScrollWheel => Input.GetAxis("Mouse ScrollWheel");

    public event Action PauseEvent;

    private PlayerControls _playerControls;

    private void OnEnable()
    {
        if (_playerControls == null)
        {
            _playerControls = new PlayerControls();
            _playerControls.Player.SetCallbacks(this);
        }
        _playerControls.Player.Enable();
    }

    private void OnDisable()
    {
        if (_playerControls != null)
        {
            _playerControls.Player.Disable();
        }
    }

    private void LateUpdate()
    {
        IsJumpPressed = false;
        IsShootPressed = false;
    }

    public void OnMove(InputAction.CallbackContext context)
    {
        MoveInput = context.ReadValue<Vector2>();
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        LookInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.started) IsJumpPressed = true;
    }

    public void OnShoot(InputAction.CallbackContext context)
    {
        if (context.started) IsShootPressed = true;
        if (context.performed) IsShootHeld = true;
        if (context.canceled) IsShootHeld = false;
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            PauseEvent?.Invoke();
        }
    }
}