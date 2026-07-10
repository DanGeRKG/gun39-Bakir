using UnityEngine;

public class DoorController : MonoBehaviour
{
    [Header("Настройки двери")]
    public Vector3 openOffset = new Vector3(0, 3f, 0);
    public float openSpeed = 5f;
    public AudioClip doorSound;

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private bool isOpen = false;
    private AudioSource audioSource;

    void Start()
    {
        closedPosition = transform.position;
        openPosition = closedPosition + openOffset;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
    }

    void Update()
    {
        Vector3 targetPos = isOpen ? openPosition : closedPosition;
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * openSpeed);
    }

    public void Interact()
    {
        isOpen = !isOpen;
        if (doorSound != null)
        {
            audioSource.PlayOneShot(doorSound);
        }
    }
}