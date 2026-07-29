using UnityEngine;

public enum WeaponType
{
    Pistol,
    Rifle,
    Shotgun,
    Sniper,
    Melee,
    Throwable
}

[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Game/Weapon Data", order = 1)]
public class WeaponDataSO : ScriptableObject
{
    [Header("“ип оружи€")]
    public string weaponName = "Gun";
    public WeaponType weaponType;
    public bool isAutomatic = false;

    [Header("’арактеристики стрельбы")]
    public float damage = 20f;
    public float fireRate = 0.1f;
    public float range = 100f;
    public int magSize = 30;
    public float reloadTime = 1.5f;
    public int maxPenetrations = 1;

    [Header("ќсобенности (ƒробовик / √раната)")]
    public int shotgunPellets = 8;
    public GameObject projectilePrefab;
    public float throwForce = 15f;

    [Header("ќтдача и разброс")]
    public float baseSpread = 0.02f;
    public float maxSpread = 0.1f;
    public float spreadIncrease = 0.01f;
    public float recoilKickback = 0.1f;
    public float recoilRotation = 5f;
    public float cameraRecoilUp = 1f;
    public float cameraRecoilSide = 0.3f;

    [Header("«вуки")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip boltSound;
    public AudioClip hitmarkerSound;
    public AudioClip meleeHitSound;
    public AudioClip meleeMissSound;
    public float soundPitch = 1f;

    [Header("Ёффекты (VFX)")]
    public GameObject muzzleFlashPrefab;
    public GameObject tracerPrefab;
    public GameObject impactEffect;
    public GameObject bloodPrefab;
    public GameObject casingPrefab;
    public float casingEjectForce = 5f;
}