using UnityEngine;

// Второй скрипт, тоже вешаем на робота.
// Он отдельно от движения — отвечает только за "уборку" мусора.
public class VacuumCleaner : MonoBehaviour
{
    [Header("Уборка")]
    public float cleanRadius = 0.8f;   // радиус, в котором робот "видит" мусор вокруг себя
    public LayerMask trashLayer;       // какой слой считать мусором (настроим в инспекторе)
    public AudioClip cleanSound;       // звук при сборе мусора

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        // OverlapSphere возвращает список всех коллайдеров внутри воображаемой
        // сферы радиусом cleanRadius вокруг робота, но только на слое trashLayer.
        Collider[] trashItems = Physics.OverlapSphere(transform.position, cleanRadius, trashLayer);

        foreach (Collider trash in trashItems)
        {
            CollectTrash(trash.gameObject);
        }
    }

    void CollectTrash(GameObject trash)
    {
        if (cleanSound != null)
            audioSource.PlayOneShot(cleanSound);

        Destroy(trash);
    }

    // Рисует жёлтую сферу вокруг робота в редакторе, когда объект выделен —
    // удобно, чтобы глазами видеть радиус уборки и подбирать нужное значение.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, cleanRadius);
    }
}
