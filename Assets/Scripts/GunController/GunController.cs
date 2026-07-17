using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class GunController : MonoBehaviour
{
    [Header("Тип оружия (Weapon Type)")]
    public bool isMelee = false;
    public bool isAutomatic = false;
    public bool isShotgun = false;
    public bool isSniper = false;
    public bool isThrowable = false;

    [Header("Характеристики стрельбы (Stats)")]
    public float damage = 10f;
    public float range = 100f;
    public float fireRate = 0.5f;

    [Header("Прицеливание (ADS)")]
    public Vector3 normalLocalPosition;
    public Vector3 aimLocalPosition;
    public float aimSpeed = 10f;
    public float aimFOV = 60f;
    [HideInInspector] public bool isAiming = false;

    [Header("--- НАСТРОЙКИ КАТАНЫ (ПОЗЫ) ---")]
    [Tooltip("Ставь игру на паузу, выставляй катану как нужно и копируй сюда координаты из Transform")]
    public float heavyChargeTimeRequired = 0.5f;
    public float heavyDamageMultiplier = 3f;
    public float meleeSwayMultiplier = 2.0f;
    public float meleeBobMultiplier = 1.5f;

    [Header("1. Стойки (Stances)")]
    public Vector3 meleeIdlePos = new Vector3(0.472f, 0.027f, 0.677f);
    public Vector3 meleeIdleRot = new Vector3(-82.6f, 295.7f, -219.3f);
    [Space(3)]
    public Vector3 meleeSprintPos;
    public Vector3 meleeSprintRot;

    [Header("2. Комбо при ходьбе (Walk Attacks)")]
    public Vector3 meleeWalkCombo1Pos;
    public Vector3 meleeWalkCombo1Rot;
    [Space(3)]
    public Vector3 meleeWalkCombo2Pos;
    public Vector3 meleeWalkCombo2Rot;

    [Header("2.5 Ожидание комбо (Combo Wait Pose)")]
    [Tooltip("Поза, в которой зависает катана между первым и вторым ударом")]
    public Vector3 meleeComboWaitPos;
    public Vector3 meleeComboWaitRot;

    [Header("3. Комбо в беге (Sprint Attacks)")]
    public Vector3 meleeSprintCombo1Pos;
    public Vector3 meleeSprintCombo1Rot;
    [Space(3)]
    public Vector3 meleeSprintCombo2Pos;
    public Vector3 meleeSprintCombo2Rot;

    [Header("4. Тяжелая атака (Зажатие ЛКМ)")]
    public Vector3 meleeChargePos;
    public Vector3 meleeChargeRot;
    [Space(3)]
    public Vector3 meleeHeavyStrikePos;
    public Vector3 meleeHeavyStrikeRot;

    [Header("5. Подкат (Мясорубка)")]
    public Vector3 meleeSlidePos;
    public Vector3 meleeSlideRot;

    [Header("Процедурная анимация (Weapon Bob & Sway)")]
    public float swayPosAmount = 0.02f;
    public float swayRotAmount = 3f;
    public float swaySmoothness = 12f;
    [Space(5)]
    public float idleBobAmount = 0.005f;
    public float idleBobSpeed = 1.5f;
    [Space(5)]
    public float walkBobAmountPos = 0.015f;
    public float walkBobAmountRot = 1.5f;
    public float sprintBobMultiplier = 2.5f;

    [Header("Бег с огнестрелом (Sprint Pose)")]
    public Vector3 sprintPosOffset = new Vector3(0.15f, -0.1f, 0.05f);
    public Vector3 sprintRotOffset = new Vector3(25f, -30f, 15f);

    [Header("Боеприпасы (Ammo & Reload)")]
    public int magSize = 30;
    public int totalAmmo = 90;
    public int currentAmmo;
    public float reloadTime = 2f;
    public bool autoReload = true;
    private bool isReloading = false;

    [Header("Отдача и Разброс (Recoil & Spread)")]
    public float recoilKickback = 0.2f;
    public float recoilRotation = 8f;
    public float recoilRecoverySpeed = 6f;
    public float cameraRecoilUp = 1.5f;
    public float cameraRecoilSide = 0.5f;
    public float baseSpread = 0.02f;
    public float maxSpread = 0.15f;
    public float spreadIncrease = 0.02f;
    private float _currentSpread = 0f;

    [Header("Защита от стен и пола (Avoidance)")]
    public float weaponLength = 1f;
    public float floorCheckDist = 0.3f;
    public LayerMask obstacleMask = ~0;

    [Header("Эффекты и Звуки")]
    public AudioSource audioSource;
    [Range(0.5f, 1.5f)] public float soundPitch = 1f;
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip boltSound;
    public AudioClip meleeHitSound;
    public AudioClip meleeMissSound;
    public AudioClip hitmarkerSound;

    public Transform firePoint;
    public GameObject muzzleFlashPrefab;
    public GameObject tracerPrefab;
    public GameObject impactEffect;
    public GameObject bloodPrefab;

    [Header("Гильзы (Casings)")]
    public Transform casingEjectPoint;
    public GameObject casingPrefab;
    public float casingEjectForce = 5f;
    public int maxCasingsPool = 40;
    private Queue<GameObject> _casingPool = new Queue<GameObject>();

    [Header("Специфичные (Specific)")]
    public int shotgunPellets = 5;
    public GameObject projectilePrefab;
    public float throwForce = 15f;
    public int maxPenetrations = 1;
    public Camera fpsCamera;

    private float _nextFireTime = 0f;
    private PlayerController _player;
    private Quaternion _originalRotation;
    private bool _isInitialized = false;

    private float _wallPushZ, _floorPushY, _wallRotX, _wallRotY;
    private float _currentRecoilZ = 0f, _currentRecoilRotX = 0f, _currentRecoilRotY = 0f;
    private Vector3 _currentSwayPos;
    private Quaternion _currentSwayRot = Quaternion.identity;
    private Vector3 _reloadOffsetPos = Vector3.zero;
    private Quaternion _reloadOffsetRot = Quaternion.identity;

    private Vector3 _animPos;
    private Quaternion _animRot = Quaternion.identity;

    private bool _isMeleeCharging = false;
    private bool _isMeleeMeatgrinder = false;
    private bool _isMeleeAttacking = false;

    private float _meleeChargeTimer = 0f;
    private int _comboStep = 0;
    private float _lastMeleeAttackTime = 0f;
    private float _nextSlideDamageTime = 0f;
    private float _idleBobTimer = 0f;

    public bool IsReloading() => isReloading;
    public bool IsMeleeCharging() => _isMeleeCharging;

    void Awake()
    {
        if (normalLocalPosition == Vector3.zero) normalLocalPosition = transform.localPosition;
        _originalRotation = transform.localRotation;
        _isInitialized = true;
    }

    void Start()
    {
        currentAmmo = magSize;
        _player = GetComponentInParent<PlayerController>();
        _animPos = normalLocalPosition;
        _animRot = _originalRotation;
    }

    void OnEnable()
    {
        if (_isInitialized)
        {
            isReloading = false;
            isAiming = false;
            _currentSpread = 0f;
            _currentRecoilZ = 0f; _currentRecoilRotX = 0f; _currentRecoilRotY = 0f;

            _reloadOffsetPos = Vector3.zero; _reloadOffsetRot = Quaternion.identity;
            _currentSwayPos = Vector3.zero; _currentSwayRot = Quaternion.identity;

            _isMeleeCharging = false;
            _isMeleeMeatgrinder = false;
            _isMeleeAttacking = false;
            _comboStep = 0;

            if (_player != null && _player.isGettingUp)
                transform.localPosition = normalLocalPosition - new Vector3(0, 1.5f, 0);
            else
            {
                transform.localPosition = normalLocalPosition;
                transform.localRotation = _originalRotation;
            }
            SetWeaponVisible(true);
        }
    }

    void Update()
    {
        if (_player != null && (_player.isDead || _player.isKnockedDown)) return;

        bool canUseWeapon = !(_player != null && _player.isGettingUp);
        bool isSprinting = (_player != null && _player.isSprinting);
        bool canAim = canUseWeapon && !(_player != null && _player.isSliding) && !isSprinting;

        _currentSpread = Mathf.Lerp(_currentSpread, 0f, Time.deltaTime * 5f);
        _currentRecoilZ = Mathf.Lerp(_currentRecoilZ, 0f, Time.deltaTime * recoilRecoverySpeed);
        _currentRecoilRotX = Mathf.Lerp(_currentRecoilRotX, 0f, Time.deltaTime * recoilRecoverySpeed);
        _currentRecoilRotY = Mathf.Lerp(_currentRecoilRotY, 0f, Time.deltaTime * recoilRecoverySpeed);

        isAiming = (!isMelee && !isThrowable) && canAim && Input.GetMouseButton(1) && !isReloading;

        if (isMelee && canUseWeapon)
        {
            if (_comboStep > 0 && Time.time > _lastMeleeAttackTime + fireRate + 0.5f) _comboStep = 0;

            if (_player != null && _player.isSliding)
            {
                _isMeleeCharging = false;
                _meleeChargeTimer = 0f;

                if (Input.GetMouseButton(0))
                {
                    _isMeleeMeatgrinder = true;
                    if (Time.time >= _nextSlideDamageTime)
                    {
                        _nextSlideDamageTime = Time.time + 0.15f;
                        Collider[] hits = Physics.OverlapSphere(_player.transform.position, 2.5f);
                        bool hitAnyone = false;
                        foreach (var h in hits)
                        {
                            Enemy e = h.GetComponentInParent<Enemy>();
                            if (e != null) { e.TakeDamage(damage * 0.5f); hitAnyone = true; }

                            ExplosiveBarrel b = h.GetComponentInParent<ExplosiveBarrel>();
                            if (b != null) { b.TakeDamage(damage * 0.5f, h.transform.position); hitAnyone = true; }
                        }
                        if (hitAnyone && audioSource != null && meleeHitSound != null)
                            audioSource.PlayOneShot(meleeHitSound, 0.4f);
                    }
                }
                else _isMeleeMeatgrinder = false;
            }
            else
            {
                _isMeleeMeatgrinder = false;
                if (Input.GetMouseButtonDown(0)) _meleeChargeTimer = 0f;

                if (Input.GetMouseButton(0))
                {
                    _meleeChargeTimer += Time.deltaTime;
                    if (_meleeChargeTimer >= 0.2f && !_isMeleeAttacking) _isMeleeCharging = true;
                }

                if (Input.GetMouseButtonUp(0))
                {
                    if (_isMeleeCharging)
                    {
                        _isMeleeCharging = false;
                        if (_meleeChargeTimer >= heavyChargeTimeRequired)
                            StartCoroutine(MeleeStrikeRoutine(meleeHeavyStrikePos, meleeHeavyStrikeRot, true));
                        else
                            ExecuteLightMeleeAttack(isSprinting);
                    }
                    else if (!_isMeleeAttacking) ExecuteLightMeleeAttack(isSprinting);

                    _meleeChargeTimer = 0f;
                }
            }
        }

        Vector3 targetBasePos = isMelee ? meleeIdlePos : normalLocalPosition;
        Quaternion targetBaseRot = isMelee ? Quaternion.Euler(meleeIdleRot) : _originalRotation;

        if (isAiming)
        {
            targetBasePos = aimLocalPosition;
        }
        else if (isMelee)
        {
            if (_isMeleeMeatgrinder)
            {
                targetBasePos = meleeSlidePos;
                targetBaseRot = Quaternion.Euler(meleeSlideRot);
            }
            else if (_isMeleeCharging)
            {
                targetBasePos = meleeChargePos;
                targetBaseRot = Quaternion.Euler(meleeChargeRot);
            }
            else if (_comboStep == 1 && !_isMeleeAttacking)
            {
                targetBasePos = meleeComboWaitPos;
                targetBaseRot = Quaternion.Euler(meleeComboWaitRot);
            }
            else if (isSprinting && !_isMeleeAttacking)
            {
                targetBasePos = meleeSprintPos;
                targetBaseRot = Quaternion.Euler(meleeSprintRot);
            }
        }
        else if (isSprinting && canUseWeapon && !isReloading)
        {
            targetBasePos += sprintPosOffset;
            targetBaseRot *= Quaternion.Euler(sprintRotOffset);
        }

        if (!_isMeleeAttacking)
        {
            float transitionSpeed = isMelee ? 15f : (isAiming ? aimSpeed : 10f);
            _animPos = Vector3.Lerp(_animPos, targetBasePos, Time.deltaTime * transitionSpeed);
            _animRot = Quaternion.Slerp(_animRot, targetBaseRot, Time.deltaTime * transitionSpeed);
        }

        if (canUseWeapon)
        {
            float currentIdleBobSpeed = idleBobSpeed;
            float currentIdleBobAmount = idleBobAmount;
            if (_player != null && _player.IsExhausted())
            {
                currentIdleBobSpeed *= 2f;
                currentIdleBobAmount *= 3.5f;
            }

            float currentMeleeSwayMult = isMelee ? meleeSwayMultiplier : 1f;
            float currentMeleeBobMult = isMelee ? meleeBobMultiplier : 1f;

            _idleBobTimer += Time.deltaTime * currentIdleBobSpeed;

            Vector3 bobPosOffset = new Vector3(Mathf.Cos(_idleBobTimer) * currentIdleBobAmount * 0.5f * currentMeleeBobMult, Mathf.Sin(_idleBobTimer) * currentIdleBobAmount * currentMeleeBobMult, 0);

            float mouseX = Input.GetAxisRaw("Mouse X");
            float mouseY = Input.GetAxisRaw("Mouse Y");

            Vector3 targetSwayPos = new Vector3(-mouseX * swayPosAmount * currentMeleeSwayMult, -mouseY * swayPosAmount * currentMeleeSwayMult, 0) + bobPosOffset;
            Quaternion targetSwayRot = Quaternion.Euler(mouseY * swayRotAmount * currentMeleeSwayMult, -mouseX * swayRotAmount * currentMeleeSwayMult, mouseX * swayRotAmount * 0.5f * currentMeleeSwayMult);

            if (_player != null && !_player.IsEffectivelyGrounded())
            {
                float fallDip = Mathf.Clamp(_player.GetVelocityY() * 0.002f, -0.08f, 0.08f);
                targetSwayPos.y += fallDip * currentMeleeBobMult;
            }

            float speed = _player != null ? _player.GetVelocityMagnitude() : 0f;
            if (_player != null && _player.IsEffectivelyGrounded() && speed > 0.5f && !isAiming && !_player.isSliding)
            {
                float syncedBobTime = _player.GetBobTimer();
                float mult = (isSprinting ? sprintBobMultiplier : 1f) * currentMeleeBobMult;

                targetSwayPos += new Vector3(Mathf.Cos(syncedBobTime) * walkBobAmountPos * mult, -Mathf.Abs(Mathf.Sin(syncedBobTime)) * walkBobAmountPos * mult, 0);

                float pitch = Mathf.Abs(Mathf.Sin(syncedBobTime)) * walkBobAmountRot * mult;
                float yaw = Mathf.Cos(syncedBobTime) * walkBobAmountRot * mult;
                float roll = Mathf.Cos(syncedBobTime) * walkBobAmountRot * mult;
                targetSwayRot *= Quaternion.Euler(pitch, yaw, roll);
            }

            _currentSwayPos = Vector3.Lerp(_currentSwayPos, targetSwayPos, Time.deltaTime * swaySmoothness);
            _currentSwayRot = Quaternion.Slerp(_currentSwayRot, targetSwayRot, Time.deltaTime * swaySmoothness);
        }

        float targetPushZ = 0f, targetPushY = 0f, targetRotX = 0f, targetRotY = 0f;
        if (Physics.Raycast(fpsCamera.transform.position, fpsCamera.transform.forward, out RaycastHit hit, weaponLength, obstacleMask))
        {
            if (hit.transform.root != transform.root && !hit.collider.isTrigger)
            {
                float pushBack = weaponLength - hit.distance;
                targetPushZ = -pushBack * 0.5f; targetRotX = -pushBack * 40f; targetRotY = pushBack * 15f;
            }
        }
        if (Physics.Raycast(fpsCamera.transform.position, Vector3.down, out RaycastHit floorHit, floorCheckDist, obstacleMask))
        {
            if (floorHit.transform.root != transform.root && !floorHit.collider.isTrigger)
            {
                float pushUp = floorCheckDist - floorHit.distance;
                targetPushY = pushUp * 0.8f; targetRotX -= pushUp * 30f;
            }
        }
        _wallPushZ = Mathf.Lerp(_wallPushZ, targetPushZ, Time.deltaTime * 15f);
        _floorPushY = Mathf.Lerp(_floorPushY, targetPushY, Time.deltaTime * 15f);
        _wallRotX = Mathf.Lerp(_wallRotX, targetRotX, Time.deltaTime * 15f);
        _wallRotY = Mathf.Lerp(_wallRotY, targetRotY, Time.deltaTime * 15f);

        Vector3 finalPos = _animPos + _currentSwayPos;
        Quaternion finalRot = _animRot * _currentSwayRot;

        finalPos.z += _wallPushZ;
        finalPos.y += _floorPushY;
        finalRot *= Quaternion.Euler(_wallRotX, _wallRotY, 0);

        finalPos.z -= _currentRecoilZ;
        finalRot *= Quaternion.Euler(-_currentRecoilRotX, _currentRecoilRotY, 0);

        finalPos += _reloadOffsetPos;
        finalRot *= _reloadOffsetRot;

        transform.localPosition = finalPos;
        transform.localRotation = finalRot;

        if (!canUseWeapon || isReloading || isMelee) return;

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magSize && totalAmmo > 0)
        {
            StartCoroutine(ReloadRoutine()); return;
        }

        bool tryToShoot = isAutomatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (isSprinting) tryToShoot = false;

        if (tryToShoot && Time.time >= _nextFireTime)
        {
            if (currentAmmo > 0) { _nextFireTime = Time.time + fireRate; Shoot(); }
            else if (totalAmmo > 0 && autoReload) StartCoroutine(ReloadRoutine());
        }
        else if (isThrowable && Input.GetMouseButtonDown(0) && Time.time >= _nextFireTime)
        {
            _nextFireTime = Time.time + fireRate;
            StartCoroutine(ThrowRoutine());
        }
    }

    void SetWeaponVisible(bool state)
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();
        foreach (var r in renderers) r.enabled = state;
    }

    public void AddAmmo(int amount)
    {
        totalAmmo += amount;
        if (_player != null) _player.UpdateUI();
    }
}