using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Zenject;

public partial class PlayerController : MonoBehaviour
{
    [Inject] private InputReader _inputReader;

    [Header("Настройки движения")]
    public float moveSpeed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float slideSpeed = 12f;
    public float jumpHeight = 2f;
    public float gravity = 25f;

    [Header("Физика инерции и Гор")]
    [Range(0f, 1f)] public float airControlMultiplier = 0.3f;
    private Vector3 _currentMovementXZ;
    private Vector3 _slopeSlideVelocity;
    private Vector3 _hitNormal;

    [Header("Приземление и Урон от падения")]
    public float safeFallSpeed = -12f;
    public float fallDamageMultiplier = 2.5f;
    [Space(5)]
    public float lightDropSpeed = -3f;
    public float heavyDropSpeed = -8f;
    [Space(5)]
    public float lightLandingSlowdown = 0.7f;
    public float heavyLandingSlowdown = 0.2f;
    public float landingRecoverySpeed = 4f;
    private float _currentSpeedMultiplier = 1f;
    private float _landingDip = 0f;
    private float _lastFallVelocity = 0f;

    [Header("Паркур (Parkour System) - Подготовка")]
    public bool canParkour = true;
    [HideInInspector] public bool isVaulting = false;
    [HideInInspector] public bool isWallRunning = false;
    [HideInInspector] public bool isLedgeGrabbing = false;

    [Header("Динамика камеры (Action Camera)")]
    public float bobAmplitudeY = 0.08f;
    public float bobAmplitudeX = 0.04f;
    public float walkBobFrequency = 10f;
    public float sprintBobFrequency = 16f;
    public float strafeTilt = 2f;
    public float stepTiltAmount = 1.5f;
    [Space(5)]
    public float airTiltMultiplier = 2.5f;
    public float landingTiltMultiplier = 12f;
    public float forwardAirTilt = 4f;
    public float landingPitchMultiplier = 10f;

    private float _bobTimer;
    private bool _canPlayStepSound = true;
    private float _currentTilt = 0f;
    private float _airPitch = 0f;
    private bool _wasGroundedLastFrame;
    private float _targetBaseCameraY;
    private float _timeSinceGrounded = 0f;

    [Header("Настройки наклона (Leaning)")]
    public float leanAngle = 15f;
    public float leanOffset = 0.4f;
    public float leanSpeed = 10f;
    private float _currentLeanAngle = 0f;
    private float _currentLeanOffset = 0f;

    [Header("Звуки шагов и подката")]
    public AudioSource audioSource;
    public AudioClip[] footstepSounds;
    public AudioClip slideSound;

    [Header("Выносливость и Одышка")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;
    public float jumpStaminaCost = 15f;
    public float slideStaminaCost = 20f;
    public AudioClip exhaustionSound;
    private AudioSource _exhaustionAudioSource;
    private float _uiStamina;

    [Header("Взрывы и Оглушение (Stun)")]
    public AudioSource tinnitusAudioSource;
    public AudioClip[] tinnitusSounds;
    [Range(0f, 100f)] public float stunSoundChance = 80f;

    [Header("Мемный крик")]
    public AudioClip[] memeScreamSounds;
    [Range(0f, 100f)] public float memeScreamChance = 10f;

    [HideInInspector] public bool isKnockedDown = false;
    [HideInInspector] public bool isGettingUp = false;
    [HideInInspector] public bool isMounted = false;
    public bool isSliding = false;
    public bool isSprinting = false;

    private Vector3 _impactVelocity;
    private float _cameraShakeDuration = 0f;
    private float _cameraShakeMagnitude = 0f;
    private Coroutine _stunCoroutine;
    private Quaternion _knockdownCameraRotation;
    private Vector3 _slideDirection;

    private float _xRotation = 0f;
    private float _yRotation = 0f;
    private float _currentMinPitch = -90f;
    private float _currentMaxPitch = 90f;
    private float _currentMinYaw = -360f;
    private float _currentMaxYaw = 360f;
    private float _baseYaw = 0f;

    [Header("Отдача камеры")]
    public float recoilSnappiness = 20f;
    public float recoilReturnSpeed = 8f;
    private float _pendingRecoilPitch = 0f;
    private float _pendingRecoilYaw = 0f;
    private float _recoveryPitch = 0f;
    private float _recoveryYaw = 0f;

    [Header("Настройки обзора")]
    public float mouseSensitivity = 200f;
    public Transform cameraTransform;
    public Camera playerCamera;
    public float normalFOV = 60f;
    public float sprintFOV = 75f;
    public float slideFOV = 85f;
    public float fovTransitionSpeed = 8f;

    [Header("Настройки высоты")]
    public float normalHeight = 2f;
    public float crouchHeight = 1f;
    public float slideHeight = 0.5f;
    public float cameraNormalY = 0.8f;
    public float cameraCrouchY = 0.3f;
    public float cameraSlideY = 0.5f;
    private float _doubleTapTime = 0.3f;
    private float _lastCtrlTime = 0f;

    [Header("Здоровье и Аптечки")]
    public float maxHealth = 100f;
    public float currentHealth;
    public bool isDead = false;
    public Transform spawnPoint;
    public int currentMedkits = 0;
    public float healAmountPerMedkit = 50f;
    public float healDuration = 2f;
    public AudioClip healUseSound;
    private bool _isHealing = false;

    [Header("Оружие и UI")]
    public GunController[] weapons;
    public int currentWeaponIndex = 0;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI medkitText;
    public TextMeshProUGUI ammoText;
    public Slider staminaSlider;
    public Image healScreenEffect;

    private CharacterController _controller;
    private Vector3 _velocity;
    private bool _isCrouching = false;
    private float _shootSprintBlockTimer = 0f;
    private bool _isExhausted = false;
    private float _meleeSlowdownTimer = 0f;
    private float _meleeSlowdownMult = 1f;

    public float GetBobTimer() => _bobTimer;
    public bool IsEffectivelyGrounded() => _timeSinceGrounded < 0.2f;
    public bool IsExhausted() => _isExhausted;
    public float GetVelocityMagnitude() => new Vector3(_controller.velocity.x, 0, _controller.velocity.z).magnitude;
    public float GetVelocityY() => _controller.velocity.y;
    public bool IsGrounded() => _controller != null && _controller.isGrounded;
    public void ApplyMeleeSlowdown(float duration, float mult) { _meleeSlowdownTimer = duration; _meleeSlowdownMult = mult; }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        _hitNormal = hit.normal;
    }

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        if (currentHealth <= 0) currentHealth = maxHealth;
        currentStamina = maxStamina;
        _uiStamina = currentStamina;
        _targetBaseCameraY = cameraNormalY;
        _yRotation = transform.eulerAngles.y;

        if (staminaSlider != null) { staminaSlider.maxValue = maxStamina; staminaSlider.value = _uiStamina; }
        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;
        if (healScreenEffect != null)
        {
            Color c = healScreenEffect.color; c.a = 0f;
            healScreenEffect.color = c; healScreenEffect.gameObject.SetActive(false);
        }

        _exhaustionAudioSource = gameObject.AddComponent<AudioSource>();
        _exhaustionAudioSource.loop = true; _exhaustionAudioSource.volume = 0f;
        if (exhaustionSound != null) { _exhaustionAudioSource.clip = exhaustionSound; _exhaustionAudioSource.Play(); }

        SpawnPlayer();
        SelectWeapon(0);
        UpdateUI();
    }

    void Update()
    {
        if (_controller.isGrounded) _timeSinceGrounded = 0f;
        else _timeSinceGrounded += Time.deltaTime;

        if (isDead)
        {
            if (!IsEffectivelyGrounded())
            {
                _velocity.y -= gravity * Time.deltaTime;
                _controller.Move(new Vector3(0, _velocity.y, 0) * Time.deltaTime);
            }
            return;
        }

        if (isKnockedDown) { HandleKnockedDownState(); return; }
        if (isGettingUp)
        {
            _velocity.y -= gravity * Time.deltaTime;
            _controller.Move(new Vector3(0, _velocity.y, 0) * Time.deltaTime);
            return;
        }

        if (_inputReader.IsInteractPressed) HandleInteraction();
        if (isMounted) { HandleLook(); return; }
        if (_inputReader.IsMedkitPressed && currentMedkits > 0 && currentHealth < maxHealth && !_isHealing) StartCoroutine(UseMedkitRoutine());
        if (canParkour) HandleParkour();

        HandleLean();
        HandleLook();
        HandleStaminaAndSprint();
        HandleMovement();
        HandleCrouchAndSlide();
        AdjustHeightSmoothly();
        HandleDynamicCamera();
        HandleFOV();
        HandleWeaponSwitching();
    }

    void LateUpdate()
    {
        if (_cameraShakeDuration > 0 && !isKnockedDown && !isGettingUp)
        {
            cameraTransform.localPosition += Random.insideUnitSphere * _cameraShakeMagnitude;
            _cameraShakeDuration -= Time.deltaTime;
        }
    }
}