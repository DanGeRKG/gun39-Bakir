using System.Collections;
using UnityEngine;

public partial class PlayerController
{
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

    void HandleWeaponSwitching()
    {
        if (weapons == null || weapons.Length == 0) return;

        for (int i = 0; i < weapons.Length && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectWeapon(i);
                break;
            }
        }

        // Прокрутка колесиком мыши
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f) 
        {
            int nextIndex = (currentWeaponIndex + 1) % weapons.Length;
            SelectWeapon(nextIndex);
        }
        else if (scroll < 0f) 
        {
            int prevIndex = (currentWeaponIndex - 1 + weapons.Length) % weapons.Length;
            SelectWeapon(prevIndex);
        }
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

    public void TakeMeleeDamage(float amount, Vector3 knockback) { TakeDamage(amount); }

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

        isDead = false; currentHealth = maxHealth;
        currentStamina = maxStamina; currentMedkits = 0;
        cameraTransform.localRotation = startRot;
        SpawnPlayer(); UpdateUI();
    }

    IEnumerator UseMedkitRoutine()
    {
        _isHealing = true; currentMedkits--; UpdateUI();
        if (audioSource != null && healUseSound != null) audioSource.PlayOneShot(healUseSound, 1f);

        float healRate = healAmountPerMedkit / healDuration;
        float t = 0;

        if (healScreenEffect != null)
        {
            healScreenEffect.gameObject.SetActive(true);
            Color c = healScreenEffect.color; c.a = 0.3f; healScreenEffect.color = c;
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
            UpdateUI(); yield return null;
        }

        if (healScreenEffect != null)
        {
            Color c = healScreenEffect.color; c.a = 0f;
            healScreenEffect.color = c; healScreenEffect.gameObject.SetActive(false);
        }
        _isHealing = false;
    }

    public void AddMedkit(int amount) { currentMedkits += amount; UpdateUI(); }

    public void UpdateUI()
    {
        if (hpText != null) hpText.text = "HP: " + Mathf.Round(currentHealth);
        if (medkitText != null) medkitText.text = "Medkits: " + currentMedkits;

        if (isKnockedDown && ammoText != null) { ammoText.text = ""; return; }

        if (ammoText != null && weapons.Length > 0 && weapons[currentWeaponIndex] != null)
        {
            GunController currentGun = weapons[currentWeaponIndex];
            if (currentGun.isMelee) ammoText.text = "Ammo: ∞";
            else ammoText.text = "Ammo: " + currentGun.currentAmmo + "/" + currentGun.totalAmmo;
        }
    }

    public void ApplyExplosionImpact(Vector3 explosionPoint, float distance, float maxDistance, bool doKnockback, float pushX, float pushY)
    {
        float intensity = 1f - (distance / maxDistance);
        if (intensity < 0) intensity = 0;

        StartCameraShake(intensity * 1.5f, intensity * 0.5f);

        if (doKnockback && !isKnockedDown && !isGettingUp)
        {
            isKnockedDown = true;
            _velocity = Vector3.zero; _impactVelocity = Vector3.zero;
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
                tinnitusAudioSource.clip = memeScreamSounds[rand]; playedSound = true;
            }
            else if (tinnitusSounds.Length > 0 && Random.Range(0f, 100f) <= stunSoundChance)
            {
                int rand = Random.Range(0, tinnitusSounds.Length);
                tinnitusAudioSource.clip = tinnitusSounds[rand]; playedSound = true;
            }
            if (playedSound)
            {
                tinnitusAudioSource.volume = intensity; tinnitusAudioSource.Play();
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
        Vector3 finalMovement = _impactVelocity; finalMovement.y = _velocity.y;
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
        isKnockedDown = false; isGettingUp = true; _velocity = Vector3.zero;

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
        _xRotation = 0f; _yRotation = targetYaw;

        if (weapons.Length > 0 && weapons[currentWeaponIndex] != null) weapons[currentWeaponIndex].gameObject.SetActive(true);
        isGettingUp = false; UpdateUI();
    }
}