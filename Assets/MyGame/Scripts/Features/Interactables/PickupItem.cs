using UnityEngine;

public class PickupItem : MonoBehaviour
{
    public enum PickupType { Health, Ammo }
    public enum AmmoCategory { Rifle, Shotgun, Sniper, Throwable }

    [Header("Настройки предмета")]
    public PickupType type;

    [Tooltip("Категория патронов (работает только если Type = Ammo)")]
    public AmmoCategory ammoCategory;

    public int amount = 30;
    public AudioClip pickupSound;

    [Header("Лимит аптечек (только для Health)")]
    [Tooltip("Сколько максимум аптечек игрок может носить с собой")]
    public int maxMedkitsAllowed = 3;

    [Header("Анимация (Парение)")]
    public float rotationSpeed = 50f;
    public float hoverAmplitude = 0.2f;
    public float hoverSpeed = 2f;

    private Vector3 _startPos;

    void Start()
    {
        _startPos = transform.position;

        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Update()
    {
        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);
        float newY = _startPos.y + Mathf.Sin(Time.time * hoverSpeed) * hoverAmplitude;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                bool wasPickedUp = false;

                if (type == PickupType.Health)
                {
                    if (player.currentMedkits < maxMedkitsAllowed)
                    {
                        int spaceLeft = maxMedkitsAllowed - player.currentMedkits;
                        int amountToGive = Mathf.Min(amount, spaceLeft);

                        player.AddMedkit(amountToGive);
                        wasPickedUp = true;
                    }
                }
                else if (type == PickupType.Ammo)
                {
                    foreach (GunController gun in player.weapons)
                    {
                        if (gun == null || gun.weaponData == null) continue;

                        bool match = false;
                        WeaponType wType = gun.weaponData.weaponType;

                        if (ammoCategory == AmmoCategory.Rifle && (wType == WeaponType.Rifle || wType == WeaponType.Pistol)) match = true;
                        else if (ammoCategory == AmmoCategory.Shotgun && wType == WeaponType.Shotgun) match = true;
                        else if (ammoCategory == AmmoCategory.Sniper && wType == WeaponType.Sniper) match = true;
                        else if (ammoCategory == AmmoCategory.Throwable && wType == WeaponType.Throwable) match = true;

                        if (match)
                        {
                            gun.AddAmmo(amount);
                            wasPickedUp = true;
                            break;
                        }
                    }
                }

                if (wasPickedUp)
                {
                    if (pickupSound != null)
                    {
                        AudioSource.PlayClipAtPoint(pickupSound, transform.position, 1f);
                    }
                    Destroy(gameObject);
                }
            }
        }
    }
}