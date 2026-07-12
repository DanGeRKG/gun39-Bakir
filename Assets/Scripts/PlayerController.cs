using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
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

    public float GetBobTimer() { return _bobTimer; }
    public bool IsEffectivelyGrounded() { return _timeSinceGrounded < 0.2f; }
    public bool IsExhausted() { return _isExhausted; }

    public void ApplyMeleeSlowdown(float duration, float mult)
    {
        _meleeSlowdownTimer = duration;
        _meleeSlowdownMult = mult;
    }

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

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = _uiStamina;
        }
        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;

        if (healScreenEffect != null)
        {
            Color c = healScreenEffect.color;
            c.a = 0f;
            healScreenEffect.color = c;
            healScreenEffect.gameObject.SetActive(false);
        }

        _exhaustionAudioSource = gameObject.AddComponent<AudioSource>();
        _exhaustionAudioSource.loop = true;
        _exhaustionAudioSource.volume = 0f;
        if (exhaustionSound != null)
        {
            _exhaustionAudioSource.clip = exhaustionSound;
            _exhaustionAudioSource.Play();
        }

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

        if (isKnockedDown)
        {
            HandleKnockedDownState();
            return;
        }
        if (isGettingUp)
        {
            _velocity.y -= gravity * Time.deltaTime;
            _controller.Move(new Vector3(0, _velocity.y, 0) * Time.deltaTime);
            return;
        }

        if (Input.GetKeyDown(KeyCode.F)) HandleInteraction();

        if (isMounted)
        {
            HandleLook();
            return;
        }

        if (Input.GetKeyDown(KeyCode.X) && currentMedkits > 0 && currentHealth < maxHealth && !_isHealing)
        {
            StartCoroutine(UseMedkitRoutine());
        }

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

    void HandleParkour()
    {
        if (isVaulting || isWallRunning || isLedgeGrabbing) return;
    }

    void AdjustHeightSmoothly()
    {
        float targetHeight = normalHeight;
        if (isSliding) targetHeight = slideHeight;
        else if (_isCrouching) targetHeight = crouchHeight;

        if (Mathf.Abs(_controller.height - targetHeight) > 0.01f)
        {
            float newHeight = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.height = newHeight;
            _controller.center = new Vector3(0, (newHeight - normalHeight) / 2f, 0);
        }
    }

    void HandleInteraction()
    {
        if (isMounted)
        {
            TurretController turret = GetComponentInParent<TurretController>();
            if (turret != null) turret.DismountTurret();
            return;
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 5f))
        {
            DestructibleDoor door = hit.collider.GetComponentInParent<DestructibleDoor>();
            if (door != null) door.Interact();

            TurretController turret = hit.collider.GetComponentInParent<TurretController>();
            if (turret != null && !turret.isAutoTurret) turret.Interact(this);
        }
    }

    public void ApplyCameraRecoil(Vector2 recoil)
    {
        _pendingRecoilPitch += recoil.x;
        _pendingRecoilYaw += recoil.y;
    }

    public void ApplyCameraRecoil(float pitchUp, float yawSide)
    {
        _pendingRecoilPitch += pitchUp;
        _pendingRecoilYaw += yawSide;
    }

    public void SetMounted(bool state, Transform mountPoint, float minPitch = -90f, float maxPitch = 90f, float minYaw = -360f, float maxYaw = 360f)
    {
        isMounted = state;
        if (state)
        {
            _controller.enabled = false;
            transform.position = mountPoint.position;
            _baseYaw = mountPoint.eulerAngles.y;
            _yRotation = _baseYaw;
            _xRotation = 0f;
            _currentMinPitch = minPitch;
            _currentMaxPitch = maxPitch;
            _currentMinYaw = minYaw;
            _currentMaxYaw = maxYaw;
            transform.parent = mountPoint.parent;
            if (cameraTransform != null) cameraTransform.localRotation = Quaternion.identity;
            if (weapons.Length > 0 && weapons[currentWeaponIndex] != null) weapons[currentWeaponIndex].gameObject.SetActive(false);
            if (ammoText != null) ammoText.text = "Mounted";
        }
        else
        {
            _controller.enabled = true;
            transform.parent = null;
            _currentMinPitch = -90f;
            _currentMaxPitch = 90f;
            _currentMinYaw = -360f;
            _currentMaxYaw = 360f;
            if (weapons.Length > 0 && weapons[currentWeaponIndex] != null) weapons[currentWeaponIndex].gameObject.SetActive(true);
            UpdateUI();
        }
    }

    void HandleLook()
    {
        if (_pendingRecoilPitch > 0)
        {
            float applyAmount = _pendingRecoilPitch * recoilSnappiness * Time.deltaTime;
            if (applyAmount > _pendingRecoilPitch) applyAmount = _pendingRecoilPitch;
            _xRotation -= applyAmount;
            _recoveryPitch += applyAmount;
            _pendingRecoilPitch -= applyAmount;
        }

        if (Mathf.Abs(_pendingRecoilYaw) > 0)
        {
            float applyAmount = _pendingRecoilYaw * recoilSnappiness * Time.deltaTime;
            if (Mathf.Abs(applyAmount) > Mathf.Abs(_pendingRecoilYaw)) applyAmount = _pendingRecoilYaw;
            _yRotation += applyAmount;
            _recoveryYaw += applyAmount;
            _pendingRecoilYaw -= applyAmount;
        }

        float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity * Time.deltaTime;

        if (mouseY < 0 && _recoveryPitch > 0)
        {
            _recoveryPitch += mouseY;
            if (_recoveryPitch < 0) _recoveryPitch = 0;
        }
        if (_recoveryYaw > 0 && mouseX < 0)
        {
            _recoveryYaw += mouseX;
            if (_recoveryYaw < 0) _recoveryYaw = 0;
        }
        else if (_recoveryYaw < 0 && mouseX > 0)
        {
            _recoveryYaw += mouseX;
            if (_recoveryYaw > 0) _recoveryYaw = 0;
        }

        if (_recoveryPitch > 0 && _pendingRecoilPitch <= 0.01f)
        {
            float recoverAmount = recoilReturnSpeed * Time.deltaTime;
            if (recoverAmount > _recoveryPitch) recoverAmount = _recoveryPitch;
            _xRotation += recoverAmount;
            _recoveryPitch -= recoverAmount;
        }

        if (Mathf.Abs(_recoveryYaw) > 0 && Mathf.Abs(_pendingRecoilYaw) <= 0.01f)
        {
            float recoverAmount = recoilReturnSpeed * Time.deltaTime * Mathf.Sign(_recoveryYaw);
            if (Mathf.Abs(recoverAmount) > Mathf.Abs(_recoveryYaw)) recoverAmount = _recoveryYaw;
            _yRotation -= recoverAmount;
            _recoveryYaw -= recoverAmount;
        }

        _xRotation -= mouseY;
        _yRotation += mouseX;
        _xRotation = Mathf.Clamp(_xRotation, _currentMinPitch, _currentMaxPitch);

        if (isMounted)
        {
            float deltaYaw = Mathf.DeltaAngle(_baseYaw, _yRotation);
            deltaYaw = Mathf.Clamp(deltaYaw, _currentMinYaw, _currentMaxYaw);
            _yRotation = _baseYaw + deltaYaw;
        }

        transform.rotation = Quaternion.Euler(0f, _yRotation, 0f);
        cameraTransform.localRotation = Quaternion.Euler(_xRotation + _airPitch, 0f, _currentLeanAngle + _currentTilt);
    }

    IEnumerator UseMedkitRoutine()
    {
        _isHealing = true;
        currentMedkits--;
        UpdateUI();

        if (audioSource != null && healUseSound != null) audioSource.PlayOneShot(healUseSound, 1f);

        float healRate = healAmountPerMedkit / healDuration;
        float t = 0;

        if (healScreenEffect != null)
        {
            healScreenEffect.gameObject.SetActive(true);
            Color c = healScreenEffect.color;
            c.a = 0.3f;
            healScreenEffect.color = c;
        }

        while (t < healDuration)
        {
            t += Time.deltaTime;
            currentHealth += healRate * Time.deltaTime;
            if (currentHealth > maxHealth) currentHealth = maxHealth;

            if (healScreenEffect != null)
            {
                Color c = healScreenEffect.color;
                c.a = Mathf.Lerp(0.3f, 0f, t / healDuration);
                healScreenEffect.color = c;
            }
            UpdateUI();
            yield return null;
        }

        if (healScreenEffect != null)
        {
            Color c = healScreenEffect.color;
            c.a = 0f;
            healScreenEffect.color = c;
            healScreenEffect.gameObject.SetActive(false);
        }
        _isHealing = false;
    }

    public void AddMedkit(int amount)
    {
        currentMedkits += amount;
        UpdateUI();
    }

    public void StartCameraShake(float duration, float magnitude)
    {
        _cameraShakeDuration = duration;
        _cameraShakeMagnitude = magnitude;
    }

    void HandleDynamicCamera()
    {
        float speed = new Vector3(_controller.velocity.x, 0, _controller.velocity.z).magnitude;
        float finalCameraY = _targetBaseCameraY;
        float finalCameraX = 0f;
        float stepTilt = 0f;

        float strafeInput = Input.GetAxis("Horizontal");
        float forwardInput = Input.GetAxis("Vertical");

        _landingDip = Mathf.Lerp(_landingDip, 0f, Time.deltaTime * landingRecoverySpeed);
        finalCameraY += _landingDip;

        if (IsEffectivelyGrounded() && speed > 0.5f && !isSliding && !isVaulting && !isWallRunning)
        {
            float freq = isSprinting ? sprintBobFrequency : walkBobFrequency;

            GunController gun = weapons[currentWeaponIndex];
            if (gun != null && gun.IsMeleeCharging()) freq *= 1.2f;

            _bobTimer += Time.deltaTime * freq;

            float bobY = Mathf.Abs(Mathf.Sin(_bobTimer)) * -bobAmplitudeY;
            finalCameraY += bobY;

            finalCameraX = Mathf.Cos(_bobTimer * 0.5f) * bobAmplitudeX;

            stepTilt = Mathf.Cos(_bobTimer * 0.5f) * (isSprinting ? stepTiltAmount * 1.5f : stepTiltAmount);

            if (Mathf.Sin(_bobTimer) < -0.9f && _canPlayStepSound)
            {
                PlayFootstep();
                _canPlayStepSound = false;
            }
            if (Mathf.Sin(_bobTimer) > 0.5f) _canPlayStepSound = true;
        }
        else
        {
            _bobTimer = 0f;
            _canPlayStepSound = true;
        }

        if (!IsEffectivelyGrounded())
        {
            _lastFallVelocity = _velocity.y;
        }
        else if (!_wasGroundedLastFrame)
        {
            float severity = Mathf.Clamp01(Mathf.Abs(_lastFallVelocity) / Mathf.Abs(heavyDropSpeed));

            if (Mathf.Abs(strafeInput) > 0.1f && _lastFallVelocity < lightDropSpeed)
            {
                _currentTilt += -Mathf.Sign(strafeInput) * landingTiltMultiplier * severity;
            }

            if (Mathf.Abs(forwardInput) > 0.1f && _lastFallVelocity < lightDropSpeed)
            {
                _airPitch += Mathf.Sign(forwardInput) * landingPitchMultiplier * severity;
            }

            if (_lastFallVelocity <= safeFallSpeed)
            {
                float fallDamage = Mathf.Abs(_lastFallVelocity - safeFallSpeed) * fallDamageMultiplier;
                TakeDamage(fallDamage);
                _landingDip = -0.8f;
                _currentSpeedMultiplier = heavyLandingSlowdown;
            }
            else if (_lastFallVelocity < heavyDropSpeed)
            {
                _landingDip = -0.5f;
                _currentSpeedMultiplier = heavyLandingSlowdown;
            }
            else if (_lastFallVelocity < lightDropSpeed)
            {
                _landingDip = -0.2f;
                _currentSpeedMultiplier = lightLandingSlowdown;
            }
        }
        _wasGroundedLastFrame = IsEffectivelyGrounded();

        float currentStrafeTilt = IsEffectivelyGrounded() ? strafeTilt : strafeTilt * airTiltMultiplier;
        float targetTilt = (-strafeInput * currentStrafeTilt) + stepTilt;
        _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * 5f);

        float targetAirPitch = !IsEffectivelyGrounded() ? (forwardInput * forwardAirTilt) : 0f;
        _airPitch = Mathf.Lerp(_airPitch, targetAirPitch, Time.deltaTime * 5f);

        Vector3 targetCameraPos = new Vector3(_currentLeanOffset + finalCameraX, finalCameraY, cameraTransform.localPosition.z);
        cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetCameraPos, Time.deltaTime * 15f);
    }

    public void ApplyExplosionImpact(Vector3 explosionPoint, float distance, float maxDistance, bool doKnockback, float pushX, float pushY)
    {
        float intensity = 1f - (distance / maxDistance);
        if (intensity < 0) intensity = 0;

        StartCameraShake(intensity * 1.5f, intensity * 0.5f);

        if (doKnockback && !isKnockedDown && !isGettingUp)
        {
            isKnockedDown = true;
            _velocity = Vector3.zero;
            _impactVelocity = Vector3.zero;
            if (weapons.Length > 0 && weapons[currentWeaponIndex] != null) weapons[currentWeaponIndex].gameObject.SetActive(false);
            UpdateUI();

            Vector3 pushDirection = (transform.position - explosionPoint).normalized;
            pushDirection.y = 0;
            _impactVelocity = pushDirection * pushX;
            _velocity.y = pushY;

            float randomPitch = Random.Range(-60f, 60f);
            float randomYaw = cameraTransform.localEulerAngles.y + Random.Range(-120f, 120f);
            float randomRoll = Random.Range(0, 2) == 0 ? Random.Range(70f, 90f) : Random.Range(-90f, -70f);

            Quaternion impactRot = Quaternion.Euler(randomPitch, 0, randomRoll);
            _knockdownCameraRotation = Quaternion.Euler(0, randomYaw, 0) * impactRot;
        }

        if (tinnitusAudioSource != null)
        {
            tinnitusAudioSource.ignoreListenerVolume = true;
            bool playedSound = false;
            if (doKnockback && memeScreamSounds.Length > 0 && Random.Range(0f, 100f) <= memeScreamChance)
            {
                int rand = Random.Range(0, memeScreamSounds.Length);
                tinnitusAudioSource.clip = memeScreamSounds[rand];
                playedSound = true;
            }
            else if (tinnitusSounds.Length > 0 && Random.Range(0f, 100f) <= stunSoundChance)
            {
                int rand = Random.Range(0, tinnitusSounds.Length);
                tinnitusAudioSource.clip = tinnitusSounds[rand];
                playedSound = true;
            }
            if (playedSound)
            {
                tinnitusAudioSource.volume = intensity;
                tinnitusAudioSource.Play();
                if (_stunCoroutine != null) StopCoroutine(_stunCoroutine);
                _stunCoroutine = StartCoroutine(MuffleWorldAudio(intensity * 4f));
            }
        }
    }

    IEnumerator MuffleWorldAudio(float stunDuration)
    {
        AudioListener.volume = 0.1f;
        yield return new WaitForSeconds(stunDuration);
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 0.5f;
            AudioListener.volume = Mathf.Lerp(0.1f, 1f, t);
            yield return null;
        }
        AudioListener.volume = 1f;
    }

    void HandleKnockedDownState()
    {
        _velocity.y -= gravity * Time.deltaTime;
        _impactVelocity = Vector3.Lerp(_impactVelocity, Vector3.zero, 3f * Time.deltaTime);
        Vector3 finalMovement = _impactVelocity;
        finalMovement.y = _velocity.y;
        _controller.height = slideHeight;
        _controller.Move(finalMovement * Time.deltaTime);
        cameraTransform.localRotation = Quaternion.Slerp(cameraTransform.localRotation, _knockdownCameraRotation, Time.deltaTime * 5f);

        if (_controller.isGrounded && _impactVelocity.magnitude < 0.5f)
        {
            if (Input.GetKeyDown(KeyCode.Space)) StartCoroutine(GetUpRoutine());
        }
    }

    IEnumerator GetUpRoutine()
    {
        isKnockedDown = false;
        isGettingUp = true;
        _velocity = Vector3.zero;

        Quaternion startRot = cameraTransform.localRotation;
        float targetYaw = transform.eulerAngles.y;
        Quaternion targetRot = Quaternion.Euler(0, 0, 0);

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 0.5f;
            cameraTransform.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }
        transform.rotation = Quaternion.Euler(0, targetYaw, 0);
        cameraTransform.localRotation = Quaternion.identity;
        _xRotation = 0f;
        _yRotation = targetYaw;

        if (weapons.Length > 0 && weapons[currentWeaponIndex] != null) weapons[currentWeaponIndex].gameObject.SetActive(true);
        isGettingUp = false;
        UpdateUI();
    }

    void HandleLean()
    {
        float targetAngle = 0f;
        float targetOffset = 0f;
        if (Input.GetKey(KeyCode.Q) && !isSprinting && !isSliding)
        {
            targetAngle = leanAngle;
            targetOffset = -leanOffset;
        }
        else if (Input.GetKey(KeyCode.E) && !isSprinting && !isSliding)
        {
            targetAngle = -leanAngle;
            targetOffset = leanOffset;
        }
        _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, targetAngle, Time.deltaTime * leanSpeed);
        _currentLeanOffset = Mathf.Lerp(_currentLeanOffset, targetOffset, Time.deltaTime * leanSpeed);
    }

    void HandleStaminaAndSprint()
    {
        bool isMeleeCharge = false;

        if (weapons.Length > 0 && weapons[currentWeaponIndex] != null)
        {
            GunController gun = weapons[currentWeaponIndex];
            isMeleeCharge = gun.IsMeleeCharging();

            if ((Input.GetMouseButton(0) || Input.GetMouseButton(1)) && !gun.IsReloading())
            {
                if (gun.isMelee || gun.isThrowable || gun.currentAmmo > 0 || Input.GetMouseButton(1))
                {
                    _shootSprintBlockTimer = 0.3f;
                }
            }
        }

        if (_shootSprintBlockTimer > 0)
        {
            _shootSprintBlockTimer -= Time.deltaTime;
        }

        if (currentStamina <= 0f) _isExhausted = true;
        else if (currentStamina > 25f) _isExhausted = false;

        if (_exhaustionAudioSource != null)
        {
            if (_isExhausted && _exhaustionAudioSource.volume < 1f)
                _exhaustionAudioSource.volume += Time.deltaTime * 2f;
            else if (!_isExhausted && _exhaustionAudioSource.volume > 0f)
                _exhaustionAudioSource.volume -= Time.deltaTime * 1f;
        }

        if (isMeleeCharge) currentStamina -= staminaDrainRate * 0.5f * Time.deltaTime;

        bool tryingToSprint = Input.GetKey(KeyCode.LeftShift) && !_isCrouching && !isSliding && Input.GetAxisRaw("Vertical") > 0 && (_shootSprintBlockTimer <= 0f || isMeleeCharge) && !_isExhausted;

        if (tryingToSprint && currentStamina > 0)
        {
            isSprinting = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;
        }
        else
        {
            isSprinting = false;
            currentStamina += staminaRegenRate * Time.deltaTime;
        }
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);

        _uiStamina = Mathf.Lerp(_uiStamina, currentStamina, Time.deltaTime * 10f);
        if (staminaSlider != null) staminaSlider.value = _uiStamina;
    }

    void HandleMovement()
    {
        if (isVaulting || isLedgeGrabbing) return;

        if (_meleeSlowdownTimer > 0) _meleeSlowdownTimer -= Time.deltaTime;
        else _meleeSlowdownMult = 1f;

        _currentSpeedMultiplier = Mathf.Lerp(_currentSpeedMultiplier, 1f, Time.deltaTime * landingRecoverySpeed);

        if (_controller.isGrounded && _velocity.y < 0) _velocity.y = -2f;

        if (Input.GetButtonDown("Jump") && IsEffectivelyGrounded() && !_isCrouching && !isSliding && !isKnockedDown && !isGettingUp)
        {
            if (currentStamina >= jumpStaminaCost && !_isExhausted)
            {
                _velocity.y = Mathf.Sqrt(jumpHeight * 2f * gravity);
                currentStamina -= jumpStaminaCost;
                _timeSinceGrounded = 1f;
            }
        }
        _velocity.y -= gravity * Time.deltaTime;

        float currentSpeed = moveSpeed;
        if (isSliding) currentSpeed = slideSpeed;
        else if (isSprinting) currentSpeed = sprintSpeed;
        else if (_isCrouching) currentSpeed = crouchSpeed;

        GunController gun = weapons[currentWeaponIndex];
        if (gun != null && gun.IsMeleeCharging()) currentSpeed *= 1.3f;

        currentSpeed *= _currentSpeedMultiplier * _meleeSlowdownMult;

        Vector3 targetDirection;

        if (isSliding)
        {
            targetDirection = _slideDirection * currentSpeed;
        }
        else
        {
            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            targetDirection = (transform.right * x + transform.forward * z).normalized * currentSpeed;
        }

        if (IsEffectivelyGrounded())
        {
            _currentMovementXZ = targetDirection;
        }
        else
        {
            _currentMovementXZ = Vector3.Lerp(_currentMovementXZ, targetDirection, Time.deltaTime * airControlMultiplier * 10f);
        }

        if (IsEffectivelyGrounded() && Vector3.Angle(Vector3.up, _hitNormal) > _controller.slopeLimit)
        {
            _slopeSlideVelocity.x += (1f - _hitNormal.y) * _hitNormal.x * (gravity * 2f) * Time.deltaTime;
            _slopeSlideVelocity.z += (1f - _hitNormal.y) * _hitNormal.z * (gravity * 2f) * Time.deltaTime;
        }
        else
        {
            _slopeSlideVelocity = Vector3.Lerp(_slopeSlideVelocity, Vector3.zero, Time.deltaTime * 5f);
        }

        Vector3 finalMovement = _currentMovementXZ + _slopeSlideVelocity;
        finalMovement.y = _velocity.y;

        _controller.Move(finalMovement * Time.deltaTime);
    }

    void PlayFootstep()
    {
        if (audioSource != null && footstepSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, footstepSounds.Length);
            audioSource.PlayOneShot(footstepSounds[randomIndex]);
        }
    }

    void HandleCrouchAndSlide()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            float z = Input.GetAxisRaw("Vertical");

            if (Time.time - _lastCtrlTime < _doubleTapTime && !isSliding && IsEffectivelyGrounded())
            {
                if (z > 0 && currentStamina >= slideStaminaCost && !_isExhausted)
                {
                    currentStamina -= slideStaminaCost;

                    float x = Input.GetAxisRaw("Horizontal");
                    _slideDirection = (transform.right * x + transform.forward * z).normalized;

                    StartCoroutine(SlideCoroutine());
                }
                else
                {
                    SetCrouchState(true);
                }
            }
            else if (!isSliding)
            {
                SetCrouchState(true);
            }
            _lastCtrlTime = Time.time;
        }

        if (Input.GetKeyUp(KeyCode.LeftControl) && !isSliding)
        {
            SetCrouchState(false);
        }
    }

    void SetCrouchState(bool state)
    {
        _isCrouching = state;
        _targetBaseCameraY = state ? cameraCrouchY : cameraNormalY;
    }

    IEnumerator SlideCoroutine()
    {
        isSliding = true;
        _isCrouching = true;

        if (audioSource != null && slideSound != null) audioSource.PlayOneShot(slideSound);
        _targetBaseCameraY = cameraSlideY;

        yield return new WaitForSeconds(0.6f);

        isSliding = false;
        if (Input.GetKey(KeyCode.LeftControl)) SetCrouchState(true);
        else SetCrouchState(false);
    }

    void HandleFOV()
    {
        if (playerCamera == null) return;
        float targetFOV = normalFOV;

        GunController currentGun = weapons[currentWeaponIndex];
        if (currentGun != null && currentGun.isAiming) targetFOV = currentGun.aimFOV;
        else if (isSliding) targetFOV = slideFOV;
        else if (isSprinting || isWallRunning) targetFOV = sprintFOV;

        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * fovTransitionSpeed);
    }

    void HandleWeaponSwitching()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectWeapon(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SelectWeapon(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) SelectWeapon(4);
    }

    void SelectWeapon(int index)
    {
        if (index < 0 || index >= weapons.Length) return;
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null) weapons[i].gameObject.SetActive(i == index);
        }
        currentWeaponIndex = index;
        UpdateUI();
    }

    public void SpawnPlayer()
    {
        if (spawnPoint != null)
        {
            _controller.enabled = false;
            transform.position = spawnPoint.position;
            transform.rotation = spawnPoint.rotation;
            _controller.center = Vector3.zero;
            _controller.enabled = true;
        }
    }

    public void Heal(float amount)
    {
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
        UpdateUI();
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;
        currentHealth -= amount;
        UpdateUI();
        if (currentHealth <= 0f) Die();
    }

    public void TakeMeleeDamage(float amount, Vector3 knockback)
    {
        TakeDamage(amount);
    }

    void Die()
    {
        isDead = true;
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        Quaternion startRot = cameraTransform.localRotation;
        Quaternion targetRot = startRot * Quaternion.Euler(0f, 0f, 80f);

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 3f;
            cameraTransform.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }
        yield return new WaitForSeconds(3f);

        isDead = false;
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        currentMedkits = 0;
        cameraTransform.localRotation = startRot;
        SpawnPlayer();
        UpdateUI();
    }

    public void UpdateUI()
    {
        if (hpText != null) hpText.text = "HP: " + Mathf.Round(currentHealth);
        if (medkitText != null) medkitText.text = "Medkits: " + currentMedkits;

        if (isKnockedDown && ammoText != null)
        {
            ammoText.text = "";
            return;
        }

        if (ammoText != null && weapons.Length > 0 && weapons[currentWeaponIndex] != null)
        {
            GunController currentGun = weapons[currentWeaponIndex];
            if (currentGun.isMelee) ammoText.text = "Ammo: ∞";
            else ammoText.text = "Ammo: " + currentGun.currentAmmo + "/" + currentGun.totalAmmo;
        }
    }

    public float GetVelocityMagnitude()
    {
        return new Vector3(_controller.velocity.x, 0, _controller.velocity.z).magnitude;
    }

    public float GetVelocityY()
    {
        return _controller.velocity.y;
    }

    public bool IsGrounded()
    {
        return _controller != null && _controller.isGrounded;
    }
}