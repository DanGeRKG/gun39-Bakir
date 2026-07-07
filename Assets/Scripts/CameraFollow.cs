using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("За кем следить")]
    public Transform target;       

    [Header("Настройки позиции")]
    public float distance = 3f;  
    public float height = 2f;     

    [Header("Плавность")]
    public float smoothSpeed = 5f; 

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 desiredPosition = target.position - (target.forward * distance) + (Vector3.up * height);

        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        transform.LookAt(target.position + (Vector3.up * 0.5f));
    }
}
