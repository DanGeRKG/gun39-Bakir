using UnityEngine;
using UnityEngine.InputSystem; 
using Entities;
using Game.GameEngine.Ecs;
using System.Collections.Generic;

public class RTSController : MonoBehaviour
{
    [Header("UI")]
    public RectTransform selectionBox;

    private Vector2 startPos;
    private List<CharacterEntity> selectedUnits = new List<CharacterEntity>();

    private void Update()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            startPos = Mouse.current.position.ReadValue();
            selectionBox.gameObject.SetActive(true);
        }

        if (Mouse.current.leftButton.isPressed)
        {
            UpdateSelectionBox(Mouse.current.position.ReadValue());
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            selectionBox.gameObject.SetActive(false);
            SelectUnits();
        }

        if (Mouse.current.rightButton.wasPressedThisFrame && selectedUnits.Count > 0)
        {
            IssueMoveCommand();
        }
    }

    private void UpdateSelectionBox(Vector2 currentMousePosition)
    {
        if (!selectionBox) return;

        float width = currentMousePosition.x - startPos.x;
        float height = currentMousePosition.y - startPos.y;

        selectionBox.sizeDelta = new Vector2(Mathf.Abs(width), Mathf.Abs(height));
        selectionBox.anchoredPosition = startPos + new Vector2(width / 2, height / 2);
    }

    private void SelectUnits()
    {
        selectedUnits.Clear();
        Vector2 min = selectionBox.anchoredPosition - (selectionBox.sizeDelta / 2);
        Vector2 max = selectionBox.anchoredPosition + (selectionBox.sizeDelta / 2);

        CharacterEntity[] allUnits = FindObjectsOfType<CharacterEntity>();
        foreach (var unit in allUnits)
        {
            if (!unit.gameObject.CompareTag("Player")) continue;

            Vector2 screenPos = Camera.main.WorldToScreenPoint(unit.transform.position);
            if (screenPos.x > min.x && screenPos.x < max.x && screenPos.y > min.y && screenPos.y < max.y)
            {
                selectedUnits.Add(unit);
            }
        }
    }

    private void IssueMoveCommand()
    {
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            var resource = hit.collider.GetComponentInParent<SampleProject.ResourceObject.ResourceEntity>();
            var enemy = hit.collider.GetComponentInParent<CharacterEntity>();

            foreach (var unit in selectedUnits)
            {
                if (resource != null)
                {
                    unit.SetData(new CommandRequest
                    {
                        type = CommandType.GATHER_RESOURCE,
                        args = resource, 
                        status = CommandStatus.IDLE
                    });
                }
                else if (enemy != null && enemy.CompareTag("Enemy"))
                {
                    unit.SetData(new CommandRequest
                    {
                        type = CommandType.ATTACK_TARGET,
                        args = enemy, 
                        status = CommandStatus.IDLE
                    });
                }
                else
                {
                    unit.SetData(new CommandRequest
                    {
                        type = CommandType.MOVE_TO_POSITION,
                        args = hit.point,
                        status = CommandStatus.IDLE
                    });
                }
            }
        }
    }
}