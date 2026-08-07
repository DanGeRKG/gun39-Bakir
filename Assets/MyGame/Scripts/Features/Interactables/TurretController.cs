using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class TurretController : MonoBehaviour
{
    [Header("Режим турели")]
    public bool isAutoTurret = false;

    [Header("Настройка направления")]
    public Vector3 headOffsetRotation = Vector3.zero;

    [Header("Углы наводки (УВН и УГН)")]
    public float limitUp = -30f;
    public float limitDown = 15f;
    public float limitLeft = -60f;
    public float limitRight = 60f;

    [Header("Баланс (Патроны)")]
    public int maxAmmo = 200;
    private int currentAmmo;

    [Header("Характеристики стрельбы")]
    public float damage = 20f;
    public float fireRate = 0.1f;
    public float range = 150f;

    [Header("Ссылки на объекты")]
    public Transform turretHead;
    public Transform firePoint;
    public Transform playerMountPoint;

    [Header("Визуал и Отдача ствола")]
    public Transform barrelToRecoil;
    public float recoilDistance = 0.2f;
    public float recoilSmoothness = 10f;
    private Vector3 _originalBarrelPos;

    [Header("Отдача камеры и Разброс")]
    public float cameraRecoilUp = 1.0f;
    public float cameraRecoilSide = 0.3f;
    public float baseSpread = 0.01f;
    public float maxSpread = 0.12f;
    public float spreadIncrease = 0.015f;
    private float _currentSpread = 0f;

    [Header("Контузия от стрельбы (Глухота)")]
    public float timeToDeafen = 4f;
    public AudioClip deafeningSound;
    private float _continuousShootTime = 0f;
    private bool _isDeafened = false;
    private AudioSource _deafenAudioSource;

    [Header("Эффекты, Звуки и Гильзы")]
    public Transform casingEjectPoint;
    public GameObject casingPrefab;
    public float casingEjectForce = 5f;
    public GameObject muzzleFlash;
    public GameObject impactEffect;
    public GameObject tracerPrefab;
    public AudioClip shootSound;
    public AudioClip emptySound;
    private AudioSource audioSource;

    private EnemyManager enemyManager;
    private PlayerController player;
    private bool isPlayerMounted = false;
    private float nextFireTime = 0f;
    private float _mountTime = 0f;

    [Inject]
    public void Construct(EnemyManager manager)
    {
        enemyManager = manager;
    }

    void Start()
    {
        currentAmmo = maxAmmo;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0.4f;
        audioSource.minDistance = 15f;
        audioSource.maxDistance = 150f;
        audioSource.volume = 1f;

        _deafenAudioSource = gameObject.AddComponent<AudioSource>();
        _deafenAudioSource.ignoreListenerVolume = true;

        if (barrelToRecoil != null) _originalBarrelPos = barrelToRecoil.localPosition;
    }

    void Update()
    {
        if (barrelToRecoil != null)
            barrelToRecoil.localPosition = Vector3.Lerp(barrelToRecoil.localPosition, _originalBarrelPos, Time.deltaTime * recoilSmoothness);

        _currentSpread = Mathf.Lerp(_currentSpread, 0f, Time.deltaTime * 3f);

        if (isPlayerMounted)
        {
            ManualUpdate();
        }
        else if (isAutoTurret)
        {
            AutoUpdate();
        }
    }

    public void Interact(PlayerController p)
    {
        if (isPlayerMounted) return;

        player = p;
        isPlayerMounted = true;
        _mountTime = Time.time;

        Transform targetMount = playerMountPoint != null ? playerMountPoint : transform;

        targetMount.SetParent(transform);
        Vector3 flatPos = transform.position - transform.forward * 1.5f;
        targetMount.position = new Vector3(flatPos.x, targetMount.position.y, flatPos.z);
        targetMount.rotation = transform.rotation;

        player.SetMounted(true, targetMount, limitUp, limitDown, limitLeft, limitRight);

        turretHead.localRotation = Quaternion.Euler(headOffsetRotation);

        _continuousShootTime = 0f;
        _isDeafened = false;
    }

    public void DismountTurret()
    {
        if (!isPlayerMounted) return;

        isPlayerMounted = false;
        _continuousShootTime = 0f;

        if (player != null) player.SetMounted(false, null);
        player = null;
    }

    void ManualUpdate()
    {
        if (Input.GetKeyDown(KeyCode.F) && Time.time > _mountTime + 0.2f)
        {
            DismountTurret();
            return;
        }

        turretHead.rotation = Quaternion.Slerp(turretHead.rotation, player.playerCamera.transform.rotation, Time.deltaTime * 20f);

        if (Input.GetMouseButton(0))
        {
            _continuousShootTime += Time.deltaTime;

            if (Time.time >= nextFireTime) Shoot();

            if (_continuousShootTime >= timeToDeafen && !_isDeafened)
            {
                _isDeafened = true;
                if (deafeningSound != null)
                {
                    _deafenAudioSource.PlayOneShot(deafeningSound);
                    StartCoroutine(MuffleWorldAudio(deafeningSound.length));
                }
                else
                {
                    StartCoroutine(MuffleWorldAudio(4f));
                }
            }
        }
        else
        {
            _continuousShootTime = Mathf.Max(0, _continuousShootTime - Time.deltaTime * 2f);
            if (_continuousShootTime < timeToDeafen * 0.5f) _isDeafened = false;
        }
    }

    IEnumerator MuffleWorldAudio(float duration)
    {
        AudioListener.volume = 0.1f;
        yield return new WaitForSeconds(duration * 0.5f);

        float t = 0;
        while (t < duration * 0.5f)
        {
            t += Time.deltaTime;
            AudioListener.volume = Mathf.Lerp(0.1f, 1f, t / (duration * 0.5f));
            yield return null;
        }
        AudioListener.volume = 1f;
    }

    void AutoUpdate()
    {
        if (enemyManager == null || currentAmmo <= 0) return;

        Transform target = enemyManager.GetClosestEnemy(transform);
        if (target != null && Vector3.Distance(transform.position, target.position) <= range)
        {
            Vector3 dir = (target.position + Vector3.up * 1f) - turretHead.position;
            turretHead.rotation = Quaternion.Slerp(turretHead.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 5f);

            if (Vector3.Angle(turretHead.forward, dir) < 10f && Time.time >= nextFireTime) Shoot();
        }
    }

    void Shoot()
    {
        nextFireTime = Time.time + fireRate;

        if (currentAmmo <= 0)
        {
            if (emptySound != null && !audioSource.isPlaying) audioSource.PlayOneShot(emptySound, 1f);
            return;
        }
        currentAmmo--;

        if (shootSound != null) audioSource.PlayOneShot(shootSound, 1f);
        if (muzzleFlash != null && firePoint != null) Destroy(Instantiate(muzzleFlash, firePoint.position, firePoint.rotation), 0.1f);
        if (barrelToRecoil != null) barrelToRecoil.localPosition -= new Vector3(0, 0, recoilDistance);

        _currentSpread = Mathf.Clamp(_currentSpread + spreadIncrease, 0, maxSpread);
        float recoilMultiplier = 1f + (_currentSpread / maxSpread);

        if (isPlayerMounted && player != null)
        {
            float kickUp = cameraRecoilUp * recoilMultiplier;
            float kickSide = Random.Range(-cameraRecoilSide, cameraRecoilSide) * recoilMultiplier;
            player.ApplyCameraRecoil(kickUp, kickSide);
        }

        if (casingPrefab != null && casingEjectPoint != null)
        {
            GameObject casing = Instantiate(casingPrefab, casingEjectPoint.position, casingEjectPoint.rotation);
            if (casing.TryGetComponent(out Rigidbody rb))
            {
                rb.AddForce((casingEjectPoint.right + casingEjectPoint.up * 0.5f) * casingEjectForce, ForceMode.Impulse);
                rb.AddTorque(new Vector3(Random.Range(-50f, 50f), Random.Range(-50f, 50f), Random.Range(-50f, 50f)));
            }
        }

        Vector3 shootDir;
        if (isPlayerMounted && player != null && player.playerCamera != null)
        {
            Ray ray = new Ray(player.playerCamera.transform.position, player.playerCamera.transform.forward);
            shootDir = (Physics.Raycast(ray, out RaycastHit camHit, range) ? camHit.point : ray.GetPoint(range)) - firePoint.position;
            shootDir.Normalize();
        }
        else shootDir = turretHead.forward;

        shootDir.x += Random.Range(-_currentSpread - baseSpread, _currentSpread + baseSpread);
        shootDir.y += Random.Range(-_currentSpread - baseSpread, _currentSpread + baseSpread);

        Vector3 targetPoint;

        if (Physics.Raycast(firePoint.position, shootDir, out RaycastHit hit, range))
        {
            targetPoint = hit.point;
            if (hit.collider.TryGetComponent(out Enemy enemy)) enemy.TakeDamage(damage);
            else if (hit.collider.TryGetComponent(out ExplosiveBarrel barrel)) barrel.TakeDamage(damage, hit.point);
            if (impactEffect != null) Instantiate(impactEffect, hit.point + hit.normal * 0.01f, Quaternion.LookRotation(hit.normal));
        }
        else
        {
            targetPoint = firePoint.position + shootDir * range;
        }

        if (tracerPrefab != null && firePoint != null)
        {
            GameObject tracer = Instantiate(tracerPrefab, firePoint.position, Quaternion.identity);
            if (tracer.TryGetComponent(out LineRenderer lr))
            {
                lr.SetPosition(0, firePoint.position);
                lr.SetPosition(1, targetPoint);
            }
            Destroy(tracer, 0.05f);
        }
    }
}