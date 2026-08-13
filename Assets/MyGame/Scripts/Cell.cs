using UnityEngine;
using UnityEngine.EventSystems;

public class Cell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("Координаты клетки на доске")]
    public int Row;
    public int Column;

    [Header("Цвет клетки")]
    public bool IsBlack;

    [Header("Материалы для подсветки")]
    [SerializeField] private Renderer _renderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _hoverMaterial;
    [SerializeField] private Material _selectedMaterial;

    [SerializeField] private Material _mandatoryMaterial;

    public void SetMandatory(bool isMandatory)
    {
        _renderer.material = isMandatory ? _mandatoryMaterial : _defaultMaterial;
    }

    public Unit OccupiedUnit { get; private set; }

    public bool IsEmpty => OccupiedUnit == null;

    public void SetUnit(Unit unit)
    {
        OccupiedUnit = unit;
    }

    public void ClearUnit()
    {
        OccupiedUnit = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _renderer.material = _hoverMaterial;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _renderer.material = _defaultMaterial;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        BattleController.Instance.HandleCellInteraction(this);
    }

    public void SetSelected(bool isSelected)
    {
        _renderer.material = isSelected ? _selectedMaterial : _defaultMaterial;
    }

    public void ApplyBaseMaterial(Material material)
    {
        _defaultMaterial = material;
        _renderer.material = material;
    }
}