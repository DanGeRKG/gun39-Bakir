using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("Динамика")]
    [Tooltip("Включить динамическую смену дня и ночи?")]
    public bool isDynamic = true;
    [Tooltip("Сколько реальных секунд длится один игровой день. 60 = 1 минута.")]
    public float dayDurationInSeconds = 120f;

    [Header("Текущее время (0-24)")]
    [Range(0f, 24f)]
    public float currentTime = 12f; 

    [Header("Угол свечения")]
    [Tooltip("Смещение солнца по оси Y, чтобы тени падали под углом, а не идеально ровно")]
    public float sunYAngle = -30f;

    [Header("Быстрые настройки (Галочки)")]
    [Tooltip("Установит время на 6:00")]
    public bool setMorning = false;
    [Tooltip("Установит время на 12:00")]
    public bool setDay = false;
    [Tooltip("Установит время на 18:00")]
    public bool setEvening = false;
    [Tooltip("Установит время на 0:00")]
    public bool setNight = false;

    private Light _sunLight;

    void Start()
    {
        _sunLight = GetComponent<Light>();
    }

    void Update()
    {
        if (isDynamic)
        {
            float timeMultiplier = 24f / dayDurationInSeconds;
            currentTime += Time.deltaTime * timeMultiplier;

            if (currentTime >= 24f)
            {
                currentTime -= 24f;
            }
        }

        UpdateSunRotation();
    }

    private void OnValidate()
    {
        if (setMorning) { currentTime = 6f; setMorning = false; }
        if (setDay) { currentTime = 12f; setDay = false; }
        if (setEvening) { currentTime = 18f; setEvening = false; }
        if (setNight) { currentTime = 24f; setNight = false; }

        UpdateSunRotation();
    }

    private void UpdateSunRotation()
    {
        float sunAngle = (currentTime / 24f) * 360f - 90f;

        transform.localRotation = Quaternion.Euler(sunAngle, sunYAngle, 0f);
    }
}