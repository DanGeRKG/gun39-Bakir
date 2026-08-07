using UnityEngine;
using Zenject;

public class ExplosiveBarrel : MonoBehaviour
{
    [Header("Здоровье и Урон")]
    public float maxHealth = 50f;
    private float currentHealth;
    public float explosionDamage = 50f;

    [Header("Механика Горения (Burning)")]
    public float burnThresholdPercent = 30f;
    public float burnDamagePerSecond = 5f;
    public GameObject burningVFX;
    public AudioClip burningSound;

    private bool isBurning = false;
    private GameObject activeBurnVFX;
    private AudioSource burnAudioSource;
    private Vector3 lastHitPoint;

    [Header("Радиусы взрыва (Distances)")]
    public float knockbackRadius = 5f;
    public float strongShakeRadius = 15f;
    public float weakShakeRadius = 30f;

    [Header("Сила отбрасывания")]
    public float pushForceHorizontal = 15f;
    public float pushForceVertical = 10f;

    [Header("Эффекты Взрыва")]
    public GameObject explosionVFX;
    public AudioClip explosionSound;

    private bool isExploded = false;

    private static readonly Collider[] _hitBuffer = new Collider[32];

    private PlayerController _player;

    [Inject]
    public void Construct(PlayerController player)
    {
        _player = player;
    }

    void Start()
    {
        currentHealth = maxHealth;

        burnAudioSource = gameObject.AddComponent<AudioSource>();
        burnAudioSource.playOnAwake = false;
        burnAudioSource.loop = true;
        burnAudioSource.spatialBlend = 1f;
        burnAudioSource.minDistance = 2f;
        burnAudioSource.maxDistance = 15f;
    }

    void Update()
    {
        if (isExploded) return;

        if (isBurning)
        {
            currentHealth -= burnDamagePerSecond * Time.deltaTime;
            if (currentHealth <= 0) Explode();
        }
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, transform.position + Vector3.up * 0.5f);
    }

    public void TakeDamage(float amount, Vector3 hitPoint)
    {
        if (isExploded) return;

        currentHealth -= amount;
        lastHitPoint = hitPoint;

        if (currentHealth <= 0)
        {
            Explode();
            return;
        }

        float currentPercent = (currentHealth / maxHealth) * 100f;
        if (currentPercent <= burnThresholdPercent && !isBurning)
        {
            StartBurning();
        }
    }

    void StartBurning()
    {
        isBurning = true;

        if (burningVFX != null)
        {
            activeBurnVFX = Instantiate(burningVFX, lastHitPoint, Quaternion.identity, transform);
        }

        if (burningSound != null && burnAudioSource != null)
        {
            burnAudioSource.clip = burningSound;
            burnAudioSource.volume = 1f;
            burnAudioSource.Play();
        }
    }

    void PlayLoudSound(AudioClip clip)
    {
        if (clip == null) return;
        GameObject audioObj = new GameObject("ExplosionAudio");
        audioObj.transform.position = transform.position;
        AudioSource src = audioObj.AddComponent<AudioSource>();
        src.clip = clip;
        src.spatialBlend = 1f;
        src.minDistance = 10f;
        src.maxDistance = 100f;
        src.volume = 1f;
        src.Play();
        Destroy(audioObj, clip.length + 0.1f);
    }

    void Explode()
    {
        isExploded = true;

        if (burnAudioSource != null) burnAudioSource.Stop();
        if (activeBurnVFX != null) Destroy(activeBurnVFX);

        if (explosionVFX != null) Instantiate(explosionVFX, transform.position, Quaternion.identity);
        PlayLoudSound(explosionSound);

        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, knockbackRadius, _hitBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = _hitBuffer[i];
            if (hit == null) continue;

            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null) enemy.TakeDamage(explosionDamage);
        }

        if (_player != null)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, _player.transform.position);

            if (distanceToPlayer <= weakShakeRadius)
            {
                bool isKnockback = distanceToPlayer <= knockbackRadius;
                if (isKnockback) _player.TakeDamage(explosionDamage / 2f);

                _player.ApplyExplosionImpact(transform.position, distanceToPlayer, weakShakeRadius, isKnockback, pushForceHorizontal, pushForceVertical);
            }
        }

        Destroy(gameObject);
    }
}