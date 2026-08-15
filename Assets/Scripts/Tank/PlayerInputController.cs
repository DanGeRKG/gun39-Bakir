using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace Tanks
{
    public class PlayerInputController : BaseInputController
    {
        [Inject] private TankControls.TankActions _tank;
        [Inject] private TankControls.TurretActions _turret;

        [SerializeField, Min(0.1f)] private float _rotateSpeed = 1f;
        [SerializeField] private bool _invertVertical = false;
        [SerializeField] private bool _invertMouseY = false;
        [SerializeField] private float _mouseSensitivity = 0.05f;
        
        private void OnEnable()
        {
            _tank.Enable();
            _turret.Enable();
        }

        private void OnDisable()
        {
            _tank.Disable();
            _turret.Disable();
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            _tank.Handbreak.performed += HandbreakChangeEventHandler;
            _tank.Handbreak.canceled += HandbreakChangeEventHandler;
            _turret.Fire.performed += FireChangeEventHandler;
        }

        public override void ManualUpdate()
        {
            var direction = _tank.Movement.ReadValue<Vector2>();
            Acceleration = _invertVertical ? -direction.y : direction.y;

            if (direction.x.Equals(0f))
                TankRotate = TankRotate + (TankRotate > 0f ? -_rotateSpeed : _rotateSpeed) * Time.deltaTime;
            else
                TankRotate = TankRotate + direction.x * _rotateSpeed * Time.deltaTime;

            TankRotate = Mathf.Clamp(TankRotate, -1f, 1f);

            Vector2 mouseDelta = _turret.Focus.ReadValue<Vector2>();
            if (_invertMouseY) mouseDelta.y = -mouseDelta.y;
            TurretRotate = mouseDelta * _mouseSensitivity;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Debug.Log("ПРЯМОЙ ВЫСТРЕЛ ИЗ ОБХОДНОГО КОДА!");
                CallFire();
            }
        }

        private void HandbreakChangeEventHandler(InputAction.CallbackContext obj)
            => HandBrake = obj.performed;

        private void FireChangeEventHandler(InputAction.CallbackContext obj)
        {
            Debug.Log("🔥 КНОПКА МЫШИ НАЖАТА! СИГНАЛ ДОШЕЛ!"); 
            CallFire();
        }
    }
}