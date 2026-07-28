using UnityEngine;
using UnityEngine.EventSystems; 

public class SwipeZone : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Связь с уровнем")]
    public BoardRotator boardRotator;
    public float rotationAngle = 90f; 

    private Vector2 startPos;
    private float swipeThreshold = 30f; 

    public void OnPointerDown(PointerEventData eventData)
    {
        startPos = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Vector2 swipeDelta = eventData.position - startPos;

        if (swipeDelta.magnitude > swipeThreshold)
        {
            boardRotator.RotateBoard(rotationAngle);
        }
    }
}