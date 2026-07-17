using System.Collections;
using UnityEngine;

public partial class GunController
{
    void ExecuteLightMeleeAttack(bool isSprintAttack)
    {
        if (Time.time > _lastMeleeAttackTime + fireRate + 0.5f) _comboStep = 0;

        Vector3 strikePos; Vector3 strikeRot;

        if (isSprintAttack)
        {
            strikePos = (_comboStep == 0) ? meleeSprintCombo1Pos : meleeSprintCombo2Pos;
            strikeRot = (_comboStep == 0) ? meleeSprintCombo1Rot : meleeSprintCombo2Rot;
        }
        else
        {
            strikePos = (_comboStep == 0) ? meleeWalkCombo1Pos : meleeWalkCombo2Pos;
            strikeRot = (_comboStep == 0) ? meleeWalkCombo1Rot : meleeWalkCombo2Rot;
        }

        _comboStep = (_comboStep + 1) % 2;
        _lastMeleeAttackTime = Time.time;

        StartCoroutine(MeleeStrikeRoutine(strikePos, strikeRot, false));
    }

    IEnumerator MeleeStrikeRoutine(Vector3 strikePos, Vector3 strikeRotEuler, bool isHeavy)
    {
        _isMeleeAttacking = true;

        if (isHeavy && _player != null)
            _player.ApplyMeleeSlowdown(1.5f, 0.2f);

        Quaternion strikeRot = Quaternion.Euler(strikeRotEuler);
        Vector3 startPos = _animPos;
        Quaternion startRot = _animRot;

        float attackPhase = fireRate * (isHeavy ? 0.2f : 0.3f);

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / attackPhase;
            _animPos = Vector3.Lerp(startPos, strikePos, t);
            _animRot = Quaternion.Slerp(startRot, strikeRot, t);
            yield return null;
        }

        if (isHeavy)
        {
            float originalDamage = damage;
            damage *= heavyDamageMultiplier;
            HitScanShoot();
            damage = originalDamage;

            if (_player != null) _player.StartCameraShake(0.4f, 0.2f);
        }
        else
        {
            HitScanShoot();
        }

        _isMeleeAttacking = false;
    }
}