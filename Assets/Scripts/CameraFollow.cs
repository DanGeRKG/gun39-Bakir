using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Связь с игроком")]
    public Transform player; 

    [Header("Настройки камеры")]
    public float smoothSpeed = 5f; 

    private Vector3 offset = new Vector3(0f, 0f, -10f);

    void LateUpdate()
    {
        if (player != null)
        {
            Vector3 desiredPosition = player.position + offset;

            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}