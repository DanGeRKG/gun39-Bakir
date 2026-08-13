using UnityEngine;
using static Primitives;

public class Battlefield : MonoBehaviour
{
    [Header("Настройки доски")]
    [SerializeField] private Cell _cellPrefab;
    [SerializeField] private Material _blackMaterial;
    [SerializeField] private Material _whiteMaterial;
    [SerializeField] private float _cellSize = 1f;

    [Header("Настройки фишек")]
    [SerializeField] private Unit _unitPrefab;
    [SerializeField] private Material _whiteUnitMaterial;
    [SerializeField] private Material _blackUnitMaterial;

    private const int BoardSize = 8;
    private Cell[,] _grid;

    private void Awake()
    {
        GenerateBoard();
        PlaceUnits();
    }

    private void GenerateBoard()
    {
        _grid = new Cell[BoardSize, BoardSize];

        for (int row = 0; row < BoardSize; row++)
        {
            for (int column = 0; column < BoardSize; column++)
            {
                Vector3 position = new Vector3(column * _cellSize, 0f, row * _cellSize);
                Cell cell = Instantiate(_cellPrefab, position, Quaternion.identity, transform);

                cell.Row = row;
                cell.Column = column;

                bool isBlack = (row + column) % 2 == 0;
                cell.IsBlack = isBlack;
                cell.name = $"Cell_{row}_{column}";
                cell.ApplyBaseMaterial(isBlack ? _blackMaterial : _whiteMaterial);

                _grid[row, column] = cell;
            }
        }
    }

    private void PlaceUnits()
    {
        for (int row = 0; row < BoardSize; row++)
        {
            for (int column = 0; column < BoardSize; column++)
            {
                Cell cell = _grid[row, column];

                if (!cell.IsBlack)
                    continue;

                Team? team = null;

                if (row < 3)
                    team = Team.Black;
                else if (row >= BoardSize - 3)
                    team = Team.White;

                if (team == null)
                    continue;

                Unit unit = Instantiate(_unitPrefab, transform);
                Material material = team == Team.White ? _whiteUnitMaterial : _blackUnitMaterial;
                unit.ApplyTeamMaterial(material);
                unit.Initialize(team.Value, cell);
            }
        }
    }

    public Cell GetCell(int row, int column)
    {
        if (row < 0 || row >= BoardSize || column < 0 || column >= BoardSize)
            return null;

        return _grid[row, column];
    }

    public Cell GetDiagonalNeighbor(Cell from, int dRow, int dColumn)
    {
        return GetCell(from.Row + dRow, from.Column + dColumn);
    }
}