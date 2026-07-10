using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("Настройки времени")]
    [Tooltip("Сколько реальных секунд длится один игровой день. 60 = 1 минута.")]
    public float dayDurationInSeconds = 120f;

    private Light _sunLight;

    void Start()
    {
        _sunLight = GetComponent<Light>();
    }

    void Update()
    {
        float rotationSpeed = 360f / dayDurationInSeconds;

        transform.Rotate(Vector3.right, rotationSpeed * Time.deltaTime);
    }
}