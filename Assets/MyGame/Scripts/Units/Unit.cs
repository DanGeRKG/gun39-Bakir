using UnityEngine;
using UnityEngine.EventSystems;
using static Primitives;

public class Unit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public bool IsKing { get; private set; }

    [SerializeField] private Vector3 _kingScaleMultiplier = new Vector3(1f, 1.5f, 1f);

    public void PromoteToKing()
    {
        if (IsKing)
            return;

        IsKing = true;
        transform.localScale = Vector3.Scale(transform.localScale, _kingScaleMultiplier);
    }

    [Header("Данные фишки")]
    public Team Team;

    public Cell CurrentCell { get; private set; }

    [Header("Подсветка")]
    [SerializeField] private Renderer _renderer;
    [SerializeField] private Material _defaultMaterial;
    [SerializeField] private Material _hoverMaterial;

    public void Initialize(Team team, Cell startCell)
    {
        Team = team;
        PlaceOnCell(startCell);
    }

    public void PlaceOnCell(Cell cell)
    {
        if (CurrentCell != null)
            CurrentCell.ClearUnit();

        CurrentCell = cell;
        cell.SetUnit(this);
        transform.position = cell.transform.position + Vector3.up * 0.5f;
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
        Debug.Log($"Клик по фишке: Team={Team}, CurrentTeam={PlayerController.Instance.CurrentTeam}, CanInteract={PlayerController.Instance.CanInteract(Team)}");

        if (!PlayerController.Instance.CanInteract(Team))
            return;

        BattleController.Instance.HandleCellInteraction(CurrentCell);
    }

    public void ApplyTeamMaterial(Material material)
    {
        _defaultMaterial = material;
        _renderer.material = material;
    }
}