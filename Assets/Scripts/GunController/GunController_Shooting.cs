using System.Collections;
using UnityEngine;

public partial class GunController
{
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
            _reloadOffsetPos = Vector3.Lerp(targetReloadPos, Vector3.zero, t / 0.4f);
            _reloadOffsetRot = Quaternion.Slerp(targetReloadRot, Quaternion.identity, t / 0.4f);
            yield return null;
        }

        _reloadOffsetPos = Vector3.zero;
        _reloadOffsetRot = Quaternion.identity;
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
                else casing = Instantiate(casingPrefab, casingEjectPoint.position, casingEjectPoint.rotation);

                casing.SetActive(true);
                Rigidbody rb = casing.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
                    Vector3 ejectDirection = casingEjectPoint.right + casingEjectPoint.up * 0.5f;
                    rb.AddForce(ejectDirection * casingEjectForce, ForceMode.Impulse);
                    rb.AddTorque(new Vector3(Random.Range(-50f, 50f), Random.Range(-50f, 50f), Random.Range(-50f, 50f)));
                }
                _casingPool.Enqueue(casing);
            }

            if (boltSound != null) StartCoroutine(PlayBoltSoundRoutine());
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

            if (_player != null && !_player.IsEffectivelyGrounded() && !isMelee && !isThrowable)
                finalSpread += 0.2f;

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

                    Enemy enemy = hit.transform.GetComponentInParent<Enemy>();
                    ExplosiveBarrel barrel = hit.transform.GetComponentInParent<ExplosiveBarrel>();
                    DestructibleDoor door = hit.transform.GetComponentInParent<DestructibleDoor>();

                    SwingDestructibleDoor swingDoor = hit.transform.GetComponentInParent<SwingDestructibleDoor>();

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
                        string weaponType = isShotgun ? "shotgun" : (isMelee ? "melee" : (isThrowable ? "throwable" : (isSniper ? "sniper" : "rifle")));
                        door.TakeDamage(hit.point, shootDirection, weaponType);
                        currentDamage *= 0.8f;
                    }
                    else if (swingDoor != null) 
                    {
                        string weaponType = isShotgun ? "shotgun" : (isMelee ? "melee" : (isThrowable ? "throwable" : (isSniper ? "sniper" : "rifle")));
                        swingDoor.TakeDamage(hit.point, shootDirection, weaponType);
                        currentDamage *= 0.8f;
                    }
                    else
                    {
                        if (impactEffect != null && !isMelee) Instantiate(impactEffect, hit.point + hit.normal * 0.001f, Quaternion.LookRotation(hit.normal));
                        break;
                    }

                    currentRayOrigin = hit.point + shootDirection * 0.2f;
                }
                else break;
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
            if (hitSomething && meleeHitSound != null) audioSource.PlayOneShot(meleeHitSound);
            else if (!hitSomething && meleeMissSound != null) audioSource.PlayOneShot(meleeMissSound);
        }
    }

    IEnumerator ThrowRoutine()
    {
        GameObject proj = Instantiate(projectilePrefab, fpsCamera.transform.position + fpsCamera.transform.forward * 1.3f, fpsCamera.transform.rotation);
        Collider projCollider = proj.GetComponent<Collider>();
        CharacterController playerCC = _player.GetComponent<CharacterController>();

        if (projCollider != null && playerCC != null) Physics.IgnoreCollision(projCollider, playerCC);

        Rigidbody rb = proj.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.AddForce(fpsCamera.transform.forward * throwForce, ForceMode.Impulse);
        }

        SetWeaponVisible(false);
        yield return new WaitForSeconds(fireRate);
        if (currentAmmo > 0 && !isReloading) SetWeaponVisible(true);
    }
}