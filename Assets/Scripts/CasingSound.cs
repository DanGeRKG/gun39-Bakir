using UnityEngine;

public class CasingSound : MonoBehaviour
{
    public AudioClip[] dropSounds;
    private AudioSource _audioSource;

    void Awake()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f; 
        _audioSource.minDistance = 2f;
        _audioSource.maxDistance = 20f;
        _audioSource.volume = 1f; 
    }

    void OnCollisionEnter(Collision col)
    {
        if (dropSounds.Length > 0 && col.relativeVelocity.magnitude > 1f && !_audioSource.isPlaying)
        {
            _audioSource.pitch = Random.Range(0.85f, 1.15f); 
            _audioSource.PlayOneShot(dropSounds[Random.Range(0, dropSounds.Length)]);
        }
    }
}