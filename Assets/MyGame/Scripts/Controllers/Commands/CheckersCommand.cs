using System.Collections.Generic;
using UnityEngine;
using static Primitives;

public class CheckersCommand : IGameplayCommand
{
    private readonly Battlefield _battlefield;
    private Cell _selectedCell;

    private readonly Dictionary<Cell, Unit> _availableMoves = new Dictionary<Cell, Unit>();

    private readonly List<Cell> _mandatoryCells = new List<Cell>();

    public void HighlightMandatoryUnits()
    {
        ClearMandatoryHighlight();

        Team currentTeam = PlayerController.Instance.CurrentTeam;

        if (!TeamHasAnyCapture(currentTeam))
            return;

        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 8; column++)
            {
                Cell cell = _battlefield.GetCell(row, column);

                if (cell != null && !cell.IsEmpty && cell.OccupiedUnit.Team == currentTeam && HasCaptureMove(cell))
                {
                    cell.SetMandatory(true);
                    _mandatoryCells.Add(cell);
                }
            }
        }
    }

    private void ClearMandatoryHighlight()
    {
        foreach (Cell cell in _mandatoryCells)
        {
            cell.SetMandatory(false);
        }

        _mandatoryCells.Clear();
    }

    public CheckersCommand(Battlefield battlefield)
    {
        _battlefield = battlefield;
    }

    public void Interact(Cell cell)
    {
        if (!cell.IsEmpty && cell.OccupiedUnit.Team == PlayerController.Instance.CurrentTeam)
        {
            SelectCell(cell);
            return;
        }

        if (_selectedCell != null && _availableMoves.ContainsKey(cell))
        {
            MakeMove(cell);
        }
    }

    private void SelectCell(Cell cell)
    {
        if (_selectedCell != null)
            _selectedCell.SetSelected(false);

        _selectedCell = cell;
        _selectedCell.SetSelected(true);

        CalculateAvailableMoves(cell);
    }

    private void CalculateAvailableMoves(Cell fromCell)
    {
        _availableMoves.Clear();

        Unit unit = fromCell.OccupiedUnit;
        bool mustCapture = TeamHasAnyCapture(unit.Team);

        if (unit.IsKing)
        {
            CalculateKingMoves(fromCell, unit.Team, mustCapture);
        }
        else
        {
            CalculateRegularMoves(fromCell, unit.Team, mustCapture);
        }
    }

    private bool TeamHasAnyCapture(Team team)
    {
        for (int row = 0; row < 8; row++)
        {
            for (int column = 0; column < 8; column++)
            {
                Cell cell = _battlefield.GetCell(row, column);

                if (cell != null && !cell.IsEmpty && cell.OccupiedUnit.Team == team && HasCaptureMove(cell))
                    return true;
            }
        }

        return false;
    }

    private void CalculateRegularMoves(Cell fromCell, Team team, bool mustCapture)
    {
        int forwardDirection = team == Team.White ? -1 : 1;

        if (!mustCapture)
        {
            int[] columnOffsets = { -1, 1 };

            foreach (int columnOffset in columnOffsets)
            {
                Cell neighbor = _battlefield.GetDiagonalNeighbor(fromCell, forwardDirection, columnOffset);

                if (neighbor != null && neighbor.IsEmpty)
                {
                    _availableMoves.Add(neighbor, null);
                }
            }
        }

        int[] rowOffsets = { -1, 1 };
        int[] allColumnOffsets = { -1, 1 };

        foreach (int rowOffset in rowOffsets)
        {
            foreach (int columnOffset in allColumnOffsets)
            {
                Cell neighbor = _battlefield.GetDiagonalNeighbor(fromCell, rowOffset, columnOffset);

                if (neighbor == null || neighbor.IsEmpty || neighbor.OccupiedUnit.Team == team)
                    continue;

                Cell landingCell = _battlefield.GetDiagonalNeighbor(neighbor, rowOffset, columnOffset);

                if (landingCell != null && landingCell.IsEmpty)
                {
                    _availableMoves.Add(landingCell, neighbor.OccupiedUnit);
                }
            }
        }
    }

    private void CalculateKingMoves(Cell fromCell, Team team, bool mustCapture)
    {
        (int rowDir, int colDir)[] directions = { (-1, -1), (-1, 1), (1, -1), (1, 1) };

        foreach (var direction in directions)
        {
            Unit enemyToCapture = null;
            int distance = 1;

            while (true)
            {
                Cell current = _battlefield.GetDiagonalNeighbor(fromCell, direction.rowDir * distance, direction.colDir * distance);

                if (current == null)
                    break;

                if (current.IsEmpty)
                {
                    if (!mustCapture || enemyToCapture != null)
                        _availableMoves.Add(current, enemyToCapture);

                    if (enemyToCapture != null)
                        break;
                }
                else if (current.OccupiedUnit.Team == team)
                {
                    break;
                }
                else
                {
                    if (enemyToCapture != null)
                        break;

                    enemyToCapture = current.OccupiedUnit;
                }

                distance++;
            }
        }
    }

    private void MakeMove(Cell targetCell)
    {
        Unit unitToCapture = _availableMoves[targetCell];
        bool wasCapture = unitToCapture != null;

        if (unitToCapture != null)
        {
            unitToCapture.CurrentCell.ClearUnit();
            Object.Destroy(unitToCapture.gameObject);
        }

        Unit movingUnit = _selectedCell.OccupiedUnit;
        _selectedCell.ClearUnit();
        movingUnit.PlaceOnCell(targetCell);

        CheckPromotion(movingUnit);

        _selectedCell.SetSelected(false);
        _selectedCell = null;
        _availableMoves.Clear();

        if (wasCapture && HasCaptureMove(movingUnit.CurrentCell))
        {
            _isChainCapture = true;
            SelectCell(movingUnit.CurrentCell);
            return;
        }

        _isChainCapture = false;
        PlayerController.Instance.SwitchTurn();
        HighlightMandatoryUnits();
    }

    private void CheckPromotion(Unit unit)
    {
        int promotionRow = unit.Team == Team.White ? 0 : 7;

        if (unit.CurrentCell.Row == promotionRow)
        {
            unit.PromoteToKing();
        }
    }

    private bool HasCaptureMove(Cell fromCell)
    {
        Unit unit = fromCell.OccupiedUnit;

        if (unit.IsKing)
        {
            (int rowDir, int colDir)[] directions = { (-1, -1), (-1, 1), (1, -1), (1, 1) };

            foreach (var direction in directions)
            {
                bool foundEnemy = false;
                int distance = 1;

                while (true)
                {
                    Cell current = _battlefield.GetDiagonalNeighbor(fromCell, direction.rowDir * distance, direction.colDir * distance);

                    if (current == null)
                        break;

                    if (current.IsEmpty)
                    {
                        if (foundEnemy)
                            return true; 

                        distance++;
                        continue;
                    }

                    if (current.OccupiedUnit.Team == unit.Team)
                        break; 

                    if (foundEnemy)
                        break; 

                    foundEnemy = true;
                    distance++;
                }
            }

            return false;
        }
        else
        {
            int[] rowOffsets = { -1, 1 }; 
            int[] columnOffsets = { -1, 1 };

            foreach (int rowOffset in rowOffsets)
            {
                foreach (int columnOffset in columnOffsets)
                {
                    Cell neighbor = _battlefield.GetDiagonalNeighbor(fromCell, rowOffset, columnOffset);

                    if (neighbor == null || neighbor.IsEmpty || neighbor.OccupiedUnit.Team == unit.Team)
                        continue;

                    Cell landingCell = _battlefield.GetDiagonalNeighbor(neighbor, rowOffset, columnOffset);

                    if (landingCell != null && landingCell.IsEmpty)
                        return true;
                }
            }

            return false;
        }
    }

    private bool _isChainCapture;
    public void Cancel()
    {
        if (_isChainCapture)
        {
            Debug.Log("Отмена запрещена - обязательное продолжение атаки");
            return;
        }

        if (_selectedCell != null)
        {
            _selectedCell.SetSelected(false);
            _selectedCell = null;
        }

        _availableMoves.Clear();
        PlayerController.Instance.SetStatus(GameStatus.Idle);
    }
}