using System.Collections;
using UnityEngine;

public class BoardRotator : MonoBehaviour
{
    public bool isRotating = false; 
    public float rotationSpeed = 300f;

    [Header("Связь с игроком")]
    public PlayerMovement player;

    public void RotateBoard(float angle)
    {
        if (!isRotating && !player.isMoving)
        {
            StartCoroutine(SmoothRotate(angle));
        }
    }

    private IEnumerator SmoothRotate(float angle)
    {
        isRotating = true;

        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = transform.rotation * Quaternion.Euler(0, 0, angle);
        float timePassed = 0f;

        while (timePassed < 1f)
        {
            timePassed += Time.deltaTime * (rotationSpeed / 100f);
            transform.rotation = Quaternion.Lerp(startRotation, targetRotation, timePassed);
            yield return null;
        }

        transform.rotation = targetRotation;
        isRotating = false;
    }
}