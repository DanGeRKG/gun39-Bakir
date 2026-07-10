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

    [Header("Урон от падения (Fall Damage)")]
    public float fallDamageThreshold = -12f;
    public float fallDamageMultiplier = 2.5f;

    [Header("Динамика камеры (Action Camera)")]
    public float bobAmplitude = 0.05f;
    public float walkBobFrequency = 12f;
    public float sprintBobFrequency = 18f;
    public float strafeTilt = 2f;
    private float _bobTimer;
    private bool _canPlayStepSound = true;
    private float _currentTilt = 0f;
    private bool _wasGroundedLastFrame;
    private float _fallVelocity;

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

    private Vector3 _impactVelocity;
    private float _cameraShakeDuration = 0f;
    private float _cameraShakeMagnitude = 0f;
    private Quaternion _knockdownCameraRotation;
    private Coroutine _stunCoroutine;
    private float _targetBaseCameraY;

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

    [Header("Выносливость")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;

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
    private bool _isSprinting = false;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;

        if (currentHealth <= 0) currentHealth = maxHealth;

        currentStamina = maxStamina;
        _targetBaseCameraY = cameraNormalY;
        _yRotation = transform.eulerAngles.y;

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = currentStamina;
        }
        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;

        if (healScreenEffect != null)
        {
            Color c = healScreenEffect.color;
            c.a = 0f;
            healScreenEffect.color = c;
            healScreenEffect.gameObject.SetActive(false);
        }

        SpawnPlayer();
        SelectWeapon(0);
        UpdateUI();
    }

    void Update()
    {
        if (isDead) return;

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

    void AdjustHeightSmoothly()
    {
        float targetHeight = normalHeight;
        if (isSliding) targetHeight = slideHeight;
        else if (_isCrouching) targetHeight = crouchHeight;

        if (Mathf.Abs(_controller.height - targetHeight) > 0.01f)
        {
            float newHeight = Mathf.Lerp(_controller.height, targetHeight, Time.deltaTime * 10f);
            _controller.height = newHeight;

            // ИСПРАВЛЕНИЕ КАРЛИКА: Правильно смещаем центр капсулы. 
            // Теперь ноги стоят четко на полу, а опускается только макушка.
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

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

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
        cameraTransform.localRotation = Quaternion.Euler(_xRotation, 0f, _currentLeanAngle + _currentTilt);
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

        if (IsGrounded() && speed > 0.5f && !isSliding)
        {
            float freq = _isSprinting ? sprintBobFrequency : walkBobFrequency;
            _bobTimer += Time.deltaTime * freq;

            float bobY = Mathf.Sin(_bobTimer) * bobAmplitude;
            finalCameraY += bobY;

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

        if (!IsGrounded())
        {
            _fallVelocity = _controller.velocity.y;
        }
        else if (!_wasGroundedLastFrame)
        {
            if (_fallVelocity <= fallDamageThreshold)
            {
                float fallDamage = Mathf.Abs(_fallVelocity + fallDamageThreshold) * fallDamageMultiplier;
                TakeDamage(fallDamage);
                StartCameraShake(0.3f, 0.2f);
                finalCameraY -= 0.6f;
            }
            else if (_fallVelocity < -5f)
            {
                StartCameraShake(0.2f, 0.1f);
                finalCameraY -= 0.3f;
            }
        }
        _wasGroundedLastFrame = IsGrounded();

        float strafeInput = Input.GetAxis("Horizontal");
        float targetTilt = -strafeInput * strafeTilt;
        _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * 5f);

        cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, new Vector3(_currentLeanOffset, finalCameraY, cameraTransform.localPosition.z), Time.deltaTime * 15f);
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
            _knockdownCameraRotation = Quaternion.Euler(randomPitch, randomYaw, randomRoll);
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
        if (Input.GetKey(KeyCode.Q) && !_isSprinting && !isSliding)
        {
            targetAngle = leanAngle;
            targetOffset = -leanOffset;
        }
        else if (Input.GetKey(KeyCode.E) && !_isSprinting && !isSliding)
        {
            targetAngle = -leanAngle;
            targetOffset = leanOffset;
        }
        _currentLeanAngle = Mathf.Lerp(_currentLeanAngle, targetAngle, Time.deltaTime * leanSpeed);
        _currentLeanOffset = Mathf.Lerp(_currentLeanOffset, targetOffset, Time.deltaTime * leanSpeed);
    }

    void HandleStaminaAndSprint()
    {
        bool tryingToSprint = Input.GetKey(KeyCode.LeftShift) && !_isCrouching && !isSliding && Input.GetAxisRaw("Vertical") > 0;
        if (tryingToSprint && currentStamina > 0)
        {
            _isSprinting = true;
            currentStamina -= staminaDrainRate * Time.deltaTime;
        }
        else
        {
            _isSprinting = false;
            currentStamina += staminaRegenRate * Time.deltaTime;
        }
        currentStamina = Mathf.Clamp(currentStamina, 0, maxStamina);
        if (staminaSlider != null) staminaSlider.value = currentStamina;
    }

    void HandleMovement()
    {
        if (_controller.isGrounded && _velocity.y < 0) _velocity.y = -2f;
        if (Input.GetButtonDown("Jump") && _controller.isGrounded && !_isCrouching && !isSliding && !isKnockedDown && !isGettingUp)
        {
            _velocity.y = Mathf.Sqrt(jumpHeight * 2f * gravity);
        }
        _velocity.y -= gravity * Time.deltaTime;

        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        Vector3 moveDirection = (transform.right * x + transform.forward * z).normalized;

        float currentSpeed = moveSpeed;
        if (isSliding) currentSpeed = slideSpeed;
        else if (_isSprinting) currentSpeed = sprintSpeed;
        else if (_isCrouching) currentSpeed = crouchSpeed;

        Vector3 finalMovement = moveDirection * currentSpeed;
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
            if (Time.time - _lastCtrlTime < _doubleTapTime && !isSliding && _controller.isGrounded)
            {
                StartCoroutine(SlideCoroutine());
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
        else if (_isSprinting) targetFOV = sprintFOV;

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
        Quaternion targetRot = Quaternion.Euler(startRot.eulerAngles.x, startRot.eulerAngles.y, -90f);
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

    public bool IsGrounded()
    {
        return _controller != null && _controller.isGrounded;
    }
}