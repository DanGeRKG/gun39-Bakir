using System.Collections;
using UnityEngine;

public partial class PlayerController
{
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

    void HandleStaminaAndSprint()
    {
        bool isMeleeCharge = false;
        if (weapons.Length > 0 && weapons[currentWeaponIndex] != null)
        {
            GunController gun = weapons[currentWeaponIndex];
            isMeleeCharge = gun.IsMeleeCharging();

            if ((Input.GetMouseButton(0) || Input.GetMouseButton(1)) && !gun.IsReloading())
            {
                if (gun.isMelee || gun.isThrowable || gun.currentAmmo > 0 || Input.GetMouseButton(1)) _shootSprintBlockTimer = 0.3f;
            }
        }

        if (_shootSprintBlockTimer > 0) _shootSprintBlockTimer -= Time.deltaTime;

        if (currentStamina <= 0f) _isExhausted = true;
        else if (currentStamina > 25f) _isExhausted = false;

        if (_exhaustionAudioSource != null)
        {
            if (_isExhausted && _exhaustionAudioSource.volume < 1f) _exhaustionAudioSource.volume += Time.deltaTime * 2f;
            else if (!_isExhausted && _exhaustionAudioSource.volume > 0f) _exhaustionAudioSource.volume -= Time.deltaTime * 1f;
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

        if (IsEffectivelyGrounded()) _currentMovementXZ = targetDirection;
        else _currentMovementXZ = Vector3.Lerp(_currentMovementXZ, targetDirection, Time.deltaTime * airControlMultiplier * 10f);

        if (IsEffectivelyGrounded() && Vector3.Angle(Vector3.up, _hitNormal) > _controller.slopeLimit)
        {
            _slopeSlideVelocity.x += (1f - _hitNormal.y) * _hitNormal.x * (gravity * 2f) * Time.deltaTime;
            _slopeSlideVelocity.z += (1f - _hitNormal.y) * _hitNormal.z * (gravity * 2f) * Time.deltaTime;
        }
        else _slopeSlideVelocity = Vector3.Lerp(_slopeSlideVelocity, Vector3.zero, Time.deltaTime * 5f);

        Vector3 finalMovement = _currentMovementXZ + _slopeSlideVelocity;
        finalMovement.y = _velocity.y;
        _controller.Move(finalMovement * Time.deltaTime);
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
                else SetCrouchState(true);
            }
            else if (!isSliding) SetCrouchState(true);

            _lastCtrlTime = Time.time;
        }

        if (Input.GetKeyUp(KeyCode.LeftControl) && !isSliding) SetCrouchState(false);
    }

    void SetCrouchState(bool state)
    {
        _isCrouching = state;
        _targetBaseCameraY = state ? cameraCrouchY : cameraNormalY;
    }

    IEnumerator SlideCoroutine()
    {
        isSliding = true; _isCrouching = true;
        if (audioSource != null && slideSound != null) audioSource.PlayOneShot(slideSound);
        _targetBaseCameraY = cameraSlideY;

        yield return new WaitForSeconds(0.6f);

        isSliding = false;
        if (Input.GetKey(KeyCode.LeftControl)) SetCrouchState(true);
        else SetCrouchState(false);
    }
}