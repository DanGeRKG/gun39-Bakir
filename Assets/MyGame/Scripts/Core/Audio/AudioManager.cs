using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using MyGame.Optimization;

namespace MyGame.Core
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioMixerGroup masterGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup ambientGroup;

        [SerializeField] private GameObject soundSourcePrefab;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void PlaySFX(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip == null || soundSourcePrefab == null) return;

            GameObject soundObj = ObjectPool.Instance != null
                ? ObjectPool.Instance.Spawn(soundSourcePrefab, position, Quaternion.identity)
                : Instantiate(soundSourcePrefab, position, Quaternion.identity);

            AudioSource source = soundObj.GetComponent<AudioSource>();
            if (source == null)
            {
                source = soundObj.AddComponent<AudioSource>();
            }

            source.clip = clip;
            source.volume = volume;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.outputAudioMixerGroup = sfxGroup;
            source.spatialBlend = 1f;
            source.Play();

            StartCoroutine(ReturnToPoolRoutine(soundObj, clip.length / source.pitch));
        }

        public void PlayAmbient(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip == null || soundSourcePrefab == null) return;

            GameObject soundObj = ObjectPool.Instance != null
                ? ObjectPool.Instance.Spawn(soundSourcePrefab, position, Quaternion.identity)
                : Instantiate(soundSourcePrefab, position, Quaternion.identity);

            AudioSource source = soundObj.GetComponent<AudioSource>();
            if (source == null)
            {
                source = soundObj.AddComponent<AudioSource>();
            }

            source.clip = clip;
            source.volume = volume;
            source.pitch = 1f;
            source.outputAudioMixerGroup = ambientGroup;
            source.spatialBlend = 1f;
            source.Play();

            StartCoroutine(ReturnToPoolRoutine(soundObj, clip.length));
        }

        private IEnumerator ReturnToPoolRoutine(GameObject obj, float duration)
        {
            yield return new WaitForSeconds(duration);

            if (ObjectPool.Instance != null)
            {
                ObjectPool.Instance.Despawn(obj);
            }
            else
            {
                Destroy(obj);
            }
        }
    }
}