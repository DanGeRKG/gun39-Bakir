using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MyGame.Optimization;

public partial class GunController
{
    [Header("—сылка на профиль оружи€")]
    public WeaponDataSO weaponData;

    private WaitForSeconds _flashWait = new WaitForSeconds(0.1f);
    private WaitForSeconds _tracerWait = new WaitForSeconds(0.05f);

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

            if (weaponData.muzzleFlashPrefab != null && firePoint != null)
            {
                GameObject flash = ObjectPool.Instance.Spawn(weaponData.muzzleFlashPrefab, firePoint.position, firePoint.rotation);
                PlayParticles(flash);
            }

            if (weaponData.casingPrefab != null && casingEjectPoint != null)
            {
                GameObject casing = ObjectPool.Instance.Spawn(weaponData.casingPrefab, casingEjectPoint.position, casingEjectPoint.rotation);
                Rigidbody rb = casing.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    Vector3 ejectDirection = casingEjectPoint.right + casingEjectPoint.up * 0.5f;
                    rb.AddForce(ejectDirection * weaponData.casingEjectForce, ForceMode.Impulse);
                    rb.AddTorque(new Vector3(Random.Range(-50f, 50f), Random.Range(-50f, 50f), Random.Range(-50f, 50f)));
                }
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

                        if (weaponData.bloodPrefab != null)
                        {
                            GameObject blood = ObjectPool.Instance.Spawn(weaponData.bloodPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                            PlayParticles(blood);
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

            if (weaponData.tracerPrefab != null && firePoint != null && weaponData.weaponType != WeaponType.Melee)
            {
                GameObject tracer = ObjectPool.Instance.Spawn(weaponData.tracerPrefab, firePoint.position, Quaternion.identity);
                if (tracer != null)
                {
                    LineRenderer lr = tracer.GetComponent<LineRenderer>();
                    if (lr != null)
                    {
                        lr.SetPosition(0, firePoint.position);
                        lr.SetPosition(1, finalTargetPoint);
                    }
                }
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
        if (weaponData.impactEffect != null && weaponData.weaponType != WeaponType.Melee)
        {
            GameObject impact = ObjectPool.Instance.Spawn(weaponData.impactEffect, hit.point + hit.normal * 0.001f, Quaternion.LookRotation(hit.normal));
            PlayParticles(impact);
        }
    }

    void PlayParticles(GameObject obj)
    {
        if (obj == null) return;
        ParticleSystem[] pss = obj.GetComponentsInChildren<ParticleSystem>();
        foreach (var ps in pss)
        {
            ps.Clear();
            ps.Play(true);
        }
    }

    IEnumerator ThrowRoutine()
    {
        if (weaponData == null || weaponData.projectilePrefab == null || fpsCamera == null) yield break;

        GameObject proj = ObjectPool.Instance.Spawn(weaponData.projectilePrefab, fpsCamera.transform.position + fpsCamera.transform.forward * 1.3f, fpsCamera.transform.rotation);
        if (proj == null) yield break;

        Collider projCollider = proj.GetComponent<Collider>();
        CharacterController playerCC = _player != null ? _player.GetComponent<CharacterController>() : null;

        if (projCollider != null && playerCC != null)
        {
            Physics.IgnoreCollision(projCollider, playerCC);
        }

        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.AddForce(fpsCamera.transform.forward * weaponData.throwForce, ForceMode.Impulse);
        }

        SetWeaponVisible(false);
        yield return new WaitForSeconds(weaponData.fireRate);
        if (currentAmmo > 0 && !isReloading) SetWeaponVisible(true);
    }
}