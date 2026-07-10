using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GunController : MonoBehaviour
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

    [Header("Инерция пушки (Sway)")]
    public float swayMultiplier = 2f;
    public float swaySmoothness = 8f;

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

    private float _currentRecoilZ = 0f;
    private float _currentRecoilRotX = 0f;
    private float _currentRecoilRotY = 0f;

    [Header("Следы от пуль и Кровь")]
    public GameObject impactEffect;
    public GameObject bloodPrefab;

    [Header("Гильзы (Casings) - Пул Объектов!")]
    public Transform casingEjectPoint;
    public GameObject casingPrefab;
    public float casingEjectForce = 5f;
    public int maxCasingsPool = 40;
    private Queue<GameObject> _casingPool = new Queue<GameObject>();

    [Header("Специфичные (Specific)")]
    public int shotgunPellets = 5;
    public GameObject projectilePrefab;
    public float throwForce = 15f;

    [Header("Прострелы (Penetration)")]
    public int maxPenetrations = 1;

    public Camera fpsCamera;

    private float _nextFireTime = 0f;
    private PlayerController _player;
    private Quaternion _originalRotation;
    private bool _isInitialized = false;

    private float _wallPushZ, _floorPushY, _wallRotX, _wallRotY;
    private Quaternion _swayRotation;

    void Awake()
    {
        _originalRotation = transform.localRotation;
        if (normalLocalPosition == Vector3.zero) normalLocalPosition = transform.localPosition;
        _isInitialized = true;
    }

    void Start()
    {
        currentAmmo = magSize;
        _player = GetComponentInParent<PlayerController>();
    }

    void OnEnable()
    {
        if (_isInitialized)
        {
            isReloading = false;
            isAiming = false;
            _swayRotation = Quaternion.identity;
            _currentSpread = 0f;

            _currentRecoilZ = 0f;
            _currentRecoilRotX = 0f;
            _currentRecoilRotY = 0f;

            if (_player != null && _player.isGettingUp)
            {
                transform.localPosition = normalLocalPosition - new Vector3(0, 1.5f, 0);
            }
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

        bool canAim = canUseWeapon && !(_player != null && _player.isSliding);

        _currentSpread = Mathf.Lerp(_currentSpread, 0f, Time.deltaTime * 5f);

        _currentRecoilZ = Mathf.Lerp(_currentRecoilZ, 0f, Time.deltaTime * recoilRecoverySpeed);
        _currentRecoilRotX = Mathf.Lerp(_currentRecoilRotX, 0f, Time.deltaTime * recoilRecoverySpeed);
        _currentRecoilRotY = Mathf.Lerp(_currentRecoilRotY, 0f, Time.deltaTime * recoilRecoverySpeed);

        if (!isMelee && !isThrowable && !isReloading)
        {
            isAiming = canAim && Input.GetMouseButton(1);
            Vector3 targetPosition = isAiming ? aimLocalPosition : normalLocalPosition;
            Quaternion targetRotation = _originalRotation;

            if (canUseWeapon)
            {
                float mouseX = Input.GetAxisRaw("Mouse X") * swayMultiplier;
                float mouseY = Input.GetAxisRaw("Mouse Y") * swayMultiplier;

                Quaternion targetSway = Quaternion.AngleAxis(-mouseY, Vector3.right) * Quaternion.AngleAxis(mouseX, Vector3.up);
                _swayRotation = Quaternion.Slerp(_swayRotation, targetSway, Time.deltaTime * swaySmoothness);
                targetRotation *= _swayRotation;
            }

            float targetPushZ = 0f, targetPushY = 0f, targetRotX = 0f, targetRotY = 0f;

            if (Physics.Raycast(fpsCamera.transform.position, fpsCamera.transform.forward, out RaycastHit hit, weaponLength, obstacleMask))
            {
                if (hit.transform.root != transform.root && !hit.collider.isTrigger)
                {
                    float pushBack = weaponLength - hit.distance;
                    targetPushZ = -pushBack * 0.5f;
                    targetRotX = -pushBack * 40f;
                    targetRotY = pushBack * 15f;
                }
            }

            if (Physics.Raycast(fpsCamera.transform.position, Vector3.down, out RaycastHit floorHit, floorCheckDist, obstacleMask))
            {
                if (floorHit.transform.root != transform.root && !floorHit.collider.isTrigger)
                {
                    float pushUp = floorCheckDist - floorHit.distance;
                    targetPushY = pushUp * 0.8f;
                    targetRotX -= pushUp * 30f;
                }
            }

            _wallPushZ = Mathf.Lerp(_wallPushZ, targetPushZ, Time.deltaTime * 15f);
            _floorPushY = Mathf.Lerp(_floorPushY, targetPushY, Time.deltaTime * 15f);
            _wallRotX = Mathf.Lerp(_wallRotX, targetRotX, Time.deltaTime * 15f);
            _wallRotY = Mathf.Lerp(_wallRotY, targetRotY, Time.deltaTime * 15f);

            targetPosition.z += _wallPushZ;
            targetPosition.y += _floorPushY;
            targetRotation *= Quaternion.Euler(_wallRotX, _wallRotY, 0);

            targetPosition.z -= _currentRecoilZ;
            targetRotation *= Quaternion.Euler(-_currentRecoilRotX, _currentRecoilRotY, 0);

            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPosition, Time.deltaTime * (canUseWeapon ? aimSpeed : 2f));
            transform.localRotation = Quaternion.Lerp(transform.localRotation, targetRotation, Time.deltaTime * 10f);
        }

        if (!canUseWeapon || isReloading) return;

        if (Input.GetKeyDown(KeyCode.R) && currentAmmo < magSize && totalAmmo > 0 && !isMelee)
        {
            StartCoroutine(ReloadRoutine());
            return;
        }

        bool tryToShoot = isAutomatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);

        if (tryToShoot && Time.time >= _nextFireTime)
        {
            if (currentAmmo > 0 || isMelee)
            {
                _nextFireTime = Time.time + fireRate;
                Shoot();
            }
            else if (totalAmmo > 0 && autoReload)
            {
                StartCoroutine(ReloadRoutine());
            }
        }
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;
        isAiming = false;

        Quaternion reloadRot = _originalRotation * Quaternion.Euler(45f, 0f, 0f);
        Vector3 reloadPos = normalLocalPosition - new Vector3(0, 0.4f, 0);

        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(_originalRotation, reloadRot, t / 0.3f);
            transform.localPosition = Vector3.Lerp(normalLocalPosition, reloadPos, t / 0.3f);
            yield return null;
        }

        if (isShotgun)
        {
            while (currentAmmo < magSize && totalAmmo > 0)
            {
                if (Input.GetMouseButtonDown(0)) break;
                yield return new WaitForSeconds(reloadTime);
                if (Input.GetMouseButtonDown(0)) break;

                currentAmmo++;
                totalAmmo--;

                if (audioSource != null && reloadSound != null)
                {
                    audioSource.pitch = soundPitch;
                    audioSource.PlayOneShot(reloadSound);
                }
                if (_player != null) _player.UpdateUI();
            }

            yield return new WaitForSeconds(0.2f);
            if (audioSource != null && boltSound != null)
            {
                audioSource.pitch = soundPitch;
                audioSource.PlayOneShot(boltSound);
            }
            yield return new WaitForSeconds(0.3f);
        }
        else
        {
            if (audioSource != null && reloadSound != null)
            {
                audioSource.pitch = soundPitch;
                audioSource.PlayOneShot(reloadSound);
            }

            yield return new WaitForSeconds(reloadTime * 0.4f);

            int ammoNeeded = magSize - currentAmmo;
            int ammoToLoad = Mathf.Min(ammoNeeded, totalAmmo);
            currentAmmo += ammoToLoad;
            totalAmmo -= ammoToLoad;
        }

        t = 0;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(reloadRot, _originalRotation, t / 0.4f);
            transform.localPosition = Vector3.Lerp(reloadPos, normalLocalPosition, t / 0.4f);
            yield return null;
        }

        transform.localRotation = _originalRotation;
        transform.localPosition = normalLocalPosition;

        isReloading = false;

        if (isThrowable) SetWeaponVisible(true);
        if (_player != null) _player.UpdateUI();
    }

    void Shoot()
    {
        if (audioSource != null && shootSound != null)
        {
            audioSource.pitch = soundPitch;
            audioSource.PlayOneShot(shootSound);
        }

        if (!isMelee)
        {
            currentAmmo--;
            if (_player != null) _player.UpdateUI();

            _currentRecoilZ = recoilKickback;
            _currentRecoilRotX = recoilRotation;
            _currentRecoilRotY = Random.Range(-recoilRotation / 3f, recoilRotation / 3f);

            if (_player != null)
            {
                float kickUp = isAiming ? cameraRecoilUp * 0.5f : cameraRecoilUp;
                float kickSide = Random.Range(-cameraRecoilSide, cameraRecoilSide);
                _player.SendMessage("ApplyCameraRecoil", new Vector2(kickUp, kickSide), SendMessageOptions.DontRequireReceiver);
            }

            _currentSpread = Mathf.Clamp(_currentSpread + spreadIncrease, 0, maxSpread);

            if (muzzleFlashPrefab != null && firePoint != null)
            {
                GameObject flash = Instantiate(muzzleFlashPrefab, firePoint.position, firePoint.rotation, firePoint);
                Destroy(flash, 0.1f);
            }

            if (casingPrefab != null && casingEjectPoint != null)
            {
                GameObject casing;

                if (_casingPool.Count >= maxCasingsPool)
                {
                    casing = _casingPool.Dequeue();
                    casing.transform.position = casingEjectPoint.position;
                    casing.transform.rotation = casingEjectPoint.rotation;
                }
                else
                {
                    casing = Instantiate(casingPrefab, casingEjectPoint.position, casingEjectPoint.rotation);
                }

                casing.SetActive(true);
                Rigidbody rb = casing.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;

                    Vector3 ejectDirection = casingEjectPoint.right + casingEjectPoint.up * 0.5f;
                    rb.AddForce(ejectDirection * casingEjectForce, ForceMode.Impulse);
                    rb.AddTorque(new Vector3(Random.Range(-50f, 50f), Random.Range(-50f, 50f), Random.Range(-50f, 50f)));
                }

                _casingPool.Enqueue(casing);
            }

            if (boltSound != null) StartCoroutine(PlayBoltSoundRoutine());
        }

        if (isMelee)
        {
            StartCoroutine(MeleeSwingRoutine());
            HitScanShoot();
            return;
        }

        if (isThrowable && projectilePrefab != null)
        {
            StartCoroutine(ThrowRoutine());
            return;
        }

        HitScanShoot();
    }

    IEnumerator PlayBoltSoundRoutine()
    {
        yield return new WaitForSeconds(fireRate * 0.4f);
        if (audioSource != null && boltSound != null)
        {
            audioSource.pitch = soundPitch;
            audioSource.PlayOneShot(boltSound);
        }
    }

    void HitScanShoot()
    {
        int shots = isShotgun ? shotgunPellets : 1;
        bool hitSomething = false;

        for (int i = 0; i < shots; i++)
        {
            Vector3 shootDirection = fpsCamera.transform.forward;

            float finalSpread = isAiming ? (baseSpread / 2f) + _currentSpread : baseSpread + _currentSpread;
            if (isShotgun) finalSpread = 0.1f;
            if (isMelee) finalSpread = 0f;

            if (_player != null && !_player.IsGrounded() && !isMelee && !isThrowable)
            {
                finalSpread += 0.2f;
            }

            shootDirection.x += Random.Range(-finalSpread, finalSpread);
            shootDirection.y += Random.Range(-finalSpread, finalSpread);

            Vector3 currentRayOrigin = fpsCamera.transform.position + fpsCamera.transform.forward * 0.5f;
            Vector3 finalTargetPoint = currentRayOrigin + shootDirection * range;
            float currentDamage = damage;

            for (int p = 0; p < maxPenetrations; p++)
            {
                if (Physics.Raycast(currentRayOrigin, shootDirection, out RaycastHit hit, range))
                {
                    hitSomething = true;
                    finalTargetPoint = hit.point;

                    Enemy enemy = hit.transform.GetComponent<Enemy>();
                    ExplosiveBarrel barrel = hit.transform.GetComponent<ExplosiveBarrel>();
                    DestructibleDoor door = hit.transform.GetComponent<DestructibleDoor>();

                    if (enemy != null)
                    {
                        if (isShotgun)
                        {
                            float distance = Vector3.Distance(fpsCamera.transform.position, hit.point);
                            if (distance > 10f) currentDamage = currentDamage * (10f / distance);
                        }

                        enemy.TakeDamage(currentDamage);
                        if (bloodPrefab != null) Instantiate(bloodPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                        if (hitmarkerSound != null) audioSource.PlayOneShot(hitmarkerSound, 0.7f);

                        currentDamage *= 0.6f;
                    }
                    else if (barrel != null)
                    {
                        barrel.TakeDamage(currentDamage, hit.point);
                        if (impactEffect != null && !isMelee) Instantiate(impactEffect, hit.point + hit.normal * 0.001f, Quaternion.LookRotation(hit.normal));
                        break;
                    }
                    else if (door != null)
                    {
                        string weaponType = "rifle";
                        if (isShotgun) weaponType = "shotgun";
                        else if (isMelee) weaponType = "melee";
                        else if (isThrowable) weaponType = "throwable";
                        else if (isSniper) weaponType = "sniper";

                        door.TakeDamage(hit.point, shootDirection, weaponType);
                        currentDamage *= 0.8f;
                    }
                    else
                    {
                        if (impactEffect != null && !isMelee) Instantiate(impactEffect, hit.point + hit.normal * 0.001f, Quaternion.LookRotation(hit.normal));
                        break;
                    }

                    currentRayOrigin = hit.point + shootDirection * 0.2f;
                }
                else
                {
                    break;
                }
            }

            if (tracerPrefab != null && firePoint != null && !isMelee)
            {
                GameObject tracer = Instantiate(tracerPrefab, firePoint.position, Quaternion.identity);
                LineRenderer lr = tracer.GetComponent<LineRenderer>();
                if (lr != null)
                {
                    lr.SetPosition(0, firePoint.position);
                    lr.SetPosition(1, finalTargetPoint);
                }
                Destroy(tracer, 0.05f);
            }
        }

        if (isMelee && audioSource != null)
        {
            audioSource.pitch = soundPitch;
            if (hitSomething && meleeHitSound != null)
                audioSource.PlayOneShot(meleeHitSound);
            else if (!hitSomething && meleeMissSound != null)
                audioSource.PlayOneShot(meleeMissSound);
        }
    }

    IEnumerator MeleeSwingRoutine()
    {
        Quaternion startRot = _originalRotation;
        Quaternion endRot = startRot * Quaternion.Euler(-60f, -45f, 0f);

        Vector3 startPos = normalLocalPosition;
        Vector3 endPos = startPos + new Vector3(-0.4f, -0.2f, 0.4f);

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * (1f / (fireRate * 0.3f));
            transform.localRotation = Quaternion.Slerp(startRot, endRot, t);
            transform.localPosition = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * (1f / (fireRate * 0.7f));
            transform.localRotation = Quaternion.Slerp(endRot, startRot, t);
            transform.localPosition = Vector3.Lerp(endPos, startPos, t);
            yield return null;
        }
        transform.localRotation = startRot;
        transform.localPosition = startPos;
    }

    IEnumerator ThrowRoutine()
    {
        GameObject proj = Instantiate(projectilePrefab, fpsCamera.transform.position + fpsCamera.transform.forward * 1.3f, fpsCamera.transform.rotation);

        Collider projCollider = proj.GetComponent<Collider>();
        CharacterController playerCC = _player.GetComponent<CharacterController>();

        if (projCollider != null && playerCC != null)
        {
            Physics.IgnoreCollision(projCollider, playerCC);
        }

        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.AddForce(fpsCamera.transform.forward * throwForce, ForceMode.Impulse);
        }

        SetWeaponVisible(false);

        yield return new WaitForSeconds(fireRate);

        if (currentAmmo > 0 && !isReloading)
        {
            SetWeaponVisible(true);
        }
    }

    void SetWeaponVisible(bool state)
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();
        foreach (var r in renderers)
        {
            r.enabled = state;
        }
    }

    public void AddAmmo(int amount)
    {
        totalAmmo += amount;
        if (_player != null) _player.UpdateUI();
    }
}