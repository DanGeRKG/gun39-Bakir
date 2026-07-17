using UnityEngine;

public partial class PlayerController
{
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

    public void StartCameraShake(float duration, float magnitude)
    {
        _cameraShakeDuration = duration;
        _cameraShakeMagnitude = magnitude;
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

        if (!IsEffectivelyGrounded()) _lastFallVelocity = _velocity.y;
        else if (!_wasGroundedLastFrame)
        {
            float severity = Mathf.Clamp01(Mathf.Abs(_lastFallVelocity) / Mathf.Abs(heavyDropSpeed));

            if (Mathf.Abs(strafeInput) > 0.1f && _lastFallVelocity < lightDropSpeed)
                _currentTilt += -Mathf.Sign(strafeInput) * landingTiltMultiplier * severity;

            if (Mathf.Abs(forwardInput) > 0.1f && _lastFallVelocity < lightDropSpeed)
                _airPitch += Mathf.Sign(forwardInput) * landingPitchMultiplier * severity;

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

    void PlayFootstep()
    {
        if (audioSource != null && footstepSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, footstepSounds.Length);
            audioSource.PlayOneShot(footstepSounds[randomIndex]);
        }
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
}