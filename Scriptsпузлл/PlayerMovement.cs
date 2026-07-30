using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerMovement : MonoBehaviour
{
    private Vector2 startTouchPosition;
    private Vector2 endTouchPosition;
    private float swipeThreshold = 50f;

    [Header("Настройки движения")]
    public float moveSpeed = 7f;
    public bool isMoving = false;

    [Header("Связь с уровнем")]
    public BoardRotator boardRotator; 

    void Update()
    {
        if (EventSystem.current.IsPointerOverGameObject()) return;

        if (isMoving) return;

        if (boardRotator != null && boardRotator.isRotating) return;

        if (Input.GetMouseButtonDown(0))
        {
            startTouchPosition = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(0))
        {
            endTouchPosition = Input.mousePosition;
            CheckSwipe();
        }
    }

    private void CheckSwipe()
    {
        Vector2 swipeDelta = endTouchPosition - startTouchPosition;

        if (swipeDelta.magnitude > swipeThreshold)
        {
            if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
            {
                if (swipeDelta.x > 0) TryMove(Vector2.right);
                else TryMove(Vector2.left);
            }
            else
            {
                if (swipeDelta.y > 0) TryMove(Vector2.up);
                else TryMove(Vector2.down);
            }
        }
    }

    private void TryMove(Vector2 direction)
    {
        Vector3 targetPosition = transform.position + (Vector3)direction;

        Collider2D[] hits = Physics2D.OverlapCircleAll(targetPosition, 0.1f);

        bool canMove = false;

        foreach (Collider2D hit in hits)
        {
            if (hit.CompareTag("GreyZone"))
            {
                canMove = true;
                break;
            }
        }

        if (canMove)
        {
            StartCoroutine(SmoothMove(targetPosition));
        }
        else
        {
            Debug.Log("Стена! Туда ехать нельзя.");
        }
    }

    private IEnumerator SmoothMove(Vector3 targetPosition)
    {
        isMoving = true;

        while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            yield return null;
        }

        transform.position = targetPosition;
        isMoving = false;
    }
}