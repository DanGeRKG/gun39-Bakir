using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class GunController
{
    [Header("Ссылка на профиль оружия")]
    public WeaponDataSO weaponData;

    [Header("Пул эффектов (Оптимизация VFX)")]
    public int maxMuzzleFlashes = 5;
    public int maxTracers = 15;
    public int maxImpacts = 30;
    public int maxBlood = 20;

    private GameObject[] _muzzleFlashPool;
    private GameObject[] _tracerPool;
    private GameObject[] _impactPool;
    private GameObject[] _bloodPool;

    private int _muzzleIndex = 0;
    private int _tracerIndex = 0;
    private int _impactIndex = 0;
    private int _bloodIndex = 0;
    private bool _poolsInitialized = false;

    private WaitForSeconds _flashWait;
    private WaitForSeconds _tracerWait;

    void InitPoolsIfNeeded()
    {
        if (_poolsInitialized || weaponData == null) return;

        _flashWait = new WaitForSeconds(0.1f);
        _tracerWait = new WaitForSeconds(0.05f);

        _muzzleFlashPool = CreatePool(weaponData.muzzleFlashPrefab, maxMuzzleFlashes, firePoint);
        _tracerPool = CreatePool(weaponData.tracerPrefab, maxTracers, null);
        _impactPool = CreatePool(weaponData.impactEffect, maxImpacts, null);
        _bloodPool = CreatePool(weaponData.bloodPrefab, maxBlood, null);

        _poolsInitialized = true;
    }

    GameObject[] CreatePool(GameObject prefab, int size, Transform parent)
    {
        if (prefab == null) return new GameObject[0];
        GameObject[] pool = new GameObject[size];
        for (int i = 0; i < size; i++)
        {
            pool[i] = Instantiate(prefab, parent);

            DestroyAfterTime dat = pool[i].GetComponent<DestroyAfterTime>();
            if (dat != null) DestroyImmediate(dat);

            ParticleSystem[] pss = pool[i].GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in pss)
            {
                var main = ps.main;
                if (main.stopAction == ParticleSystemStopAction.Destroy)
                    main.stopAction = ParticleSystemStopAction.None;
            }
            pool[i].SetActive(false);
        }
        return pool;
    }

    void PlayParticles(GameObject obj)
    {
        if (obj == null) return;
        obj.SetActive(true);
        ParticleSystem[] pss = obj.GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in pss)
        {
            ps.Clear();
            ps.Play(true);
        }
    }

    IEnumerator DisableParticleRoutine(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null) obj.SetActive(false);
    }

    IEnumerator DisableFlashRoutine(GameObject obj)
    {
        yield return _flashWait;
        if (obj != null) obj.SetActive(false);
    }

    IEnumerator DisableTracerRoutine(GameObject obj)
    {
        yield return _tracerWait;
        if (obj != null) obj.SetActive(false);
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;
        isAiming = false;

        Vector3 targetReloadPos = new Vector3(0, -0.4f, 0);
        Quaternion targetReloadRot = Quaternion.Euler(45f, 0f, 0f);

        float t = 0;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            _reloadOffsetPos = Vector3.Lerp(Vector3.zero, targetReloadPos, t / 0.3f);
            _reloadOffsetRot = Quaternion.Slerp(Quaternion.identity, targetReloadRot, t / 0.3f);
            yield return null;
        }

        if (weaponData.weaponType == WeaponType.Shotgun)
        {
            while (currentAmmo < weaponData.magSize && totalAmmo > 0)
            {
                if (Input.GetMouseButtonDown(0)) break;
                yield return new WaitForSeconds(weaponData.reloadTime);
                if (Input.GetMouseButtonDown(0)) break;

                currentAmmo++;
                totalAmmo--;

                if (audioSource != null && weaponData.reloadSound != null)
                {
                    audioSource.pitch = weaponData.soundPitch;
                    audioSource.PlayOneShot(weaponData.reloadSound);
                }
                if (_player != null) _player.UpdateUI();
            }

            yield return new WaitForSeconds(0.2f);
            if (audioSource != null && weaponData.boltSound != null)
            {
                audioSource.pitch = weaponData.soundPitch;
                audioSource.PlayOneShot(weaponData.boltSound);
            }
            yield return new WaitForSeconds(0.3f);
        }
        else
        {
            if (audioSource != null && weaponData.reloadSound != null)
            {
                audioSource.pitch = weaponData.soundPitch;
                audioSource.PlayOneShot(weaponData.reloadSound);
            }

            yield return new WaitForSeconds(weaponData.reloadTime * 0.4f);

            int ammoNeeded = weaponData.magSize - currentAmmo;
            int ammoToLoad = Mathf.Min(ammoNeeded, totalAmmo);
            currentAmmo += ammoToLoad;
            totalAmmo -= ammoToLoad;
        }

        t = 0;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            _reloadOffsetPos = Vector3.Lerp(targetReloadPos, Vector3.zero, t / 0.4f);
            _reloadOffsetRot = Quaternion.Slerp(targetReloadRot, Quaternion.identity, t / 0.4f);
            yield return null;
        }

        _reloadOffsetPos = Vector3.zero;
        _reloadOffsetRot = Quaternion.identity;
        isReloading = false;

        if (weaponData.weaponType == WeaponType.Throwable) SetWeaponVisible(true);
        if (_player != null) _player.UpdateUI();
    }

    void Shoot()
    {
        if (weaponData == null) return;

        InitPoolsIfNeeded();

        if (audioSource != null && weaponData.shootSound != null)
        {
            audioSource.pitch = weaponData.soundPitch;
            audioSource.PlayOneShot(weaponData.shootSound);
        }

        if (weaponData.weaponType != WeaponType.Melee)
        {
            currentAmmo--;
            if (_player != null) _player.UpdateUI();

            _currentRecoilZ = weaponData.recoilKickback;
            _currentRecoilRotX = weaponData.recoilRotation;
            _currentRecoilRotY = Random.Range(-weaponData.recoilRotation / 3f, weaponData.recoilRotation / 3f);

            if (_player != null)
            {
                float kickUp = isAiming ? weaponData.cameraRecoilUp * 0.5f : weaponData.cameraRecoilUp;
                float kickSide = Random.Range(-weaponData.cameraRecoilSide, weaponData.cameraRecoilSide);
                _player.ApplyCameraRecoil(kickUp, kickSide);
            }

            _currentSpread = Mathf.Clamp(_currentSpread + weaponData.spreadIncrease, 0, weaponData.maxSpread);

            if (weaponData.muzzleFlashPrefab != null && firePoint != null && _muzzleFlashPool.Length > 0)
            {
                GameObject flash = _muzzleFlashPool[_muzzleIndex];
                if (flash != null)
                {
                    flash.SetActive(false);
                    flash.transform.position = firePoint.position;
                    flash.transform.rotation = firePoint.rotation;
                    PlayParticles(flash);
                    StartCoroutine(DisableFlashRoutine(flash));
                }
                _muzzleIndex = (_muzzleIndex + 1) % _muzzleFlashPool.Length;
            }

            if (weaponData.casingPrefab != null && casingEjectPoint != null)
            {
                GameObject casing;
                if (_casingPool.Count >= maxCasingsPool)
                {
                    casing = _casingPool.Dequeue();
                    casing.transform.position = casingEjectPoint.position;
                    casing.transform.rotation = casingEjectPoint.rotation;
                }
                else casing = Instantiate(weaponData.casingPrefab, casingEjectPoint.position, casingEjectPoint.rotation);

                casing.SetActive(true);
                Rigidbody rb = casing.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                    Vector3 ejectDirection = casingEjectPoint.right + casingEjectPoint.up * 0.5f;
                    rb.AddForce(ejectDirection * weaponData.casingEjectForce, ForceMode.Impulse);
                    rb.AddTorque(new Vector3(Random.Range(-50f, 50f), Random.Range(-50f, 50f), Random.Range(-50f, 50f)));
                }
                _casingPool.Enqueue(casing);
            }

            if (weaponData.boltSound != null) StartCoroutine(PlayBoltSoundRoutine());
        }

        HitScanShoot(); 
    }

    IEnumerator PlayBoltSoundRoutine()
    {
        yield return new WaitForSeconds(weaponData.fireRate * 0.4f);
        if (audioSource != null && weaponData.boltSound != null)
        {
            audioSource.pitch = weaponData.soundPitch;
            audioSource.PlayOneShot(weaponData.boltSound);
        }
    }

    void HitScanShoot(float damageMultiplier = 1f)
    {
        InitPoolsIfNeeded();
        int shots = weaponData.weaponType == WeaponType.Shotgun ? weaponData.shotgunPellets : 1;
        bool hitSomething = false;

        for (int i = 0; i < shots; i++)
        {
            Vector3 shootDirection = fpsCamera.transform.forward;

            float finalSpread = isAiming ? (weaponData.baseSpread / 2f) + _currentSpread : weaponData.baseSpread + _currentSpread;
            if (weaponData.weaponType == WeaponType.Shotgun) finalSpread = 0.1f;
            if (weaponData.weaponType == WeaponType.Melee) finalSpread = 0f;

            if (_player != null && !_player.IsEffectivelyGrounded() && weaponData.weaponType != WeaponType.Melee && weaponData.weaponType != WeaponType.Throwable)
                finalSpread += 0.2f;

            shootDirection.x += Random.Range(-finalSpread, finalSpread);
            shootDirection.y += Random.Range(-finalSpread, finalSpread);

            Vector3 currentRayOrigin = fpsCamera.transform.position + fpsCamera.transform.forward * 0.5f;
            Vector3 finalTargetPoint = currentRayOrigin + shootDirection * weaponData.range;

            float currentDamage = weaponData.damage * damageMultiplier;

            for (int p = 0; p < weaponData.maxPenetrations; p++)
            {
                if (Physics.Raycast(currentRayOrigin, shootDirection, out RaycastHit hit, weaponData.range))
                {
                    hitSomething = true;
                    finalTargetPoint = hit.point;

                    Enemy enemy = hit.transform.GetComponentInParent<Enemy>();
                    ExplosiveBarrel barrel = hit.transform.GetComponentInParent<ExplosiveBarrel>();
                    DestructibleDoor door = hit.transform.GetComponentInParent<DestructibleDoor>();

                    if (enemy != null)
                    {
                        if (weaponData.weaponType == WeaponType.Shotgun)
                        {
                            float distance = Vector3.Distance(fpsCamera.transform.position, hit.point);
                            if (distance > 10f) currentDamage = currentDamage * (10f / distance);
                        }
                        enemy.TakeDamage(currentDamage);

                        if (weaponData.bloodPrefab != null && _bloodPool.Length > 0)
                        {
                            GameObject blood = _bloodPool[_bloodIndex];
                            if (blood != null)
                            {
                                blood.SetActive(false);
                                blood.transform.position = hit.point;
                                blood.transform.rotation = Quaternion.LookRotation(hit.normal);
                                PlayParticles(blood);
                                StartCoroutine(DisableParticleRoutine(blood, 1.5f));
                            }
                            _bloodIndex = (_bloodIndex + 1) % _bloodPool.Length;
                        }

                        if (weaponData.hitmarkerSound != null) audioSource.PlayOneShot(weaponData.hitmarkerSound, 0.7f);
                        currentDamage *= 0.6f;
                    }
                    else if (barrel != null)
                    {
                        barrel.TakeDamage(currentDamage, hit.point);
                        SpawnImpact(hit);
                        break;
                    }
                    else if (door != null)
                    {
                        string wType = weaponData.weaponType.ToString().ToLower();
                        door.TakeDamage(hit.point, shootDirection, wType);
                        currentDamage *= 0.8f;
                    }
                    else
                    {
                        SpawnImpact(hit);
                        break;
                    }

                    currentRayOrigin = hit.point + shootDirection * 0.2f;
                }
                else break;
            }

            if (weaponData.tracerPrefab != null && firePoint != null && weaponData.weaponType != WeaponType.Melee && _tracerPool.Length > 0)
            {
                GameObject tracer = _tracerPool[_tracerIndex];
                if (tracer != null)
                {
                    tracer.SetActive(false);
                    tracer.transform.position = firePoint.position;
                    LineRenderer lr = tracer.GetComponent<LineRenderer>();
                    if (lr != null)
                    {
                        lr.SetPosition(0, firePoint.position);
                        lr.SetPosition(1, finalTargetPoint);
                    }
                    tracer.SetActive(true);
                    StartCoroutine(DisableTracerRoutine(tracer));
                }
                _tracerIndex = (_tracerIndex + 1) % _tracerPool.Length;
            }
        }

        if (weaponData.weaponType == WeaponType.Melee && audioSource != null)
        {
            audioSource.pitch = weaponData.soundPitch;
            if (hitSomething && weaponData.meleeHitSound != null) audioSource.PlayOneShot(weaponData.meleeHitSound);
            else if (!hitSomething && weaponData.meleeMissSound != null) audioSource.PlayOneShot(weaponData.meleeMissSound);
        }
    }

    void SpawnImpact(RaycastHit hit)
    {
        if (weaponData.impactEffect != null && weaponData.weaponType != WeaponType.Melee && _impactPool.Length > 0)
        {
            GameObject impact = _impactPool[_impactIndex];
            if (impact != null)
            {
                impact.SetActive(false);
                impact.transform.position = hit.point + hit.normal * 0.001f;
                impact.transform.rotation = Quaternion.LookRotation(hit.normal);
                PlayParticles(impact);
                StartCoroutine(DisableParticleRoutine(impact, 2f));
            }
            _impactIndex = (_impactIndex + 1) % _impactPool.Length;
        }
    }

    IEnumerator ThrowRoutine()
    {
        GameObject proj = Instantiate(weaponData.projectilePrefab, fpsCamera.transform.position + fpsCamera.transform.forward * 1.3f, fpsCamera.transform.rotation);
        Collider projCollider = proj.GetComponent<Collider>();
        CharacterController playerCC = _player.GetComponent<CharacterController>();

        if (projCollider != null && playerCC != null) Physics.IgnoreCollision(projCollider, playerCC);

        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.AddForce(fpsCamera.transform.forward * weaponData.throwForce, ForceMode.Impulse);
        }

        SetWeaponVisible(false);
        yield return new WaitForSeconds(weaponData.fireRate);
        if (currentAmmo > 0 && !isReloading) SetWeaponVisible(true);
    }
}