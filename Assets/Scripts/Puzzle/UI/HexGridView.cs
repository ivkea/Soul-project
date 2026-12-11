using System.Collections.Generic;
using UnityEngine;

public class HexGridView : MonoBehaviour
{
    private const float Sqrt3 = 1.7320508f;

    [Header("Ссылки")]
    [SerializeField] private HexCellUI cellPrefab;
    [SerializeField] private RectTransform cellsContainer;

    [Header("Геометрия сетки")]
    [SerializeField, Min(1)] private int gridRadius = 3;
    [SerializeField, Min(1)] private float hexRadius = 60f;
    [Range(0.75f, 1f)]
    [SerializeField] private float cellFillRatio = 0.94f;
    [SerializeField] private bool blockInnerRing = true;

    [Header("Целевые порты на поле")]
    [SerializeField]
    private List<HexCoords> nightmareTargetCoords = new()
    {
        new HexCoords(3, 0)
    };
    [SerializeField]
    private List<HexCoords> lightSourceTargetCoords = new()
    {
        new HexCoords(-3, 2)
    };

    private readonly Dictionary<HexCoords, HexCellUI> cells = new();

    public IReadOnlyDictionary<HexCoords, HexCellUI> Cells => cells;
    public HexCellUI CoreCell { get; private set; }
    public float HexRadius => hexRadius;
    public float BoardOuterRadius => (gridRadius + 0.5f) * hexRadius * Sqrt3;

    private void Awake()
    {
        GenerateGrid();
    }

    public void GenerateGrid()
    {
        ClearGrid();

        if (cellPrefab == null || cellsContainer == null) return;

        var cellSize = new Vector2(
            hexRadius * Sqrt3 * cellFillRatio,
            hexRadius * 2f * cellFillRatio
        );

        for (var q = -gridRadius; q <= gridRadius; q++)
        {
            var rMin = Mathf.Max(-gridRadius, -q - gridRadius);
            var rMax = Mathf.Min(gridRadius, -q + gridRadius);

            for (var r = rMin; r <= rMax; r++)
            {
                var coords = new HexCoords(q, r);
                var cellType = ResolveCellType(coords);
                var localPos = coords.ToLocalPosition(hexRadius);

                var cell = Instantiate(cellPrefab, cellsContainer);
                cell.name = $"Hex_{q}_{r}_{cellType}";
                cell.Initialize(coords, cellType, localPos, cellSize);

                cells[coords] = cell;

                if (cellType == HexCellType.Core)
                    CoreCell = cell;
            }
        }
    }

    public bool TryGetCell(HexCoords coords, out HexCellUI cell) =>
        cells.TryGetValue(coords, out cell);

    private HexCellType ResolveCellType(HexCoords coords)
    {
        var dist = coords.DistanceFromCenter;

        if (dist == 0)
            return HexCellType.Core;

        if (blockInnerRing && dist == 1)
            return HexCellType.Blocked;

        if (nightmareTargetCoords.Contains(coords))
            return HexCellType.NightmareTarget;

        if (lightSourceTargetCoords.Contains(coords))
            return HexCellType.LightSourceTarget;

        return HexCellType.Buildable;
    }

    private void ClearGrid()
    {
        foreach (var pair in cells)
        {
            if (pair.Value != null)
                Destroy(pair.Value.gameObject);
        }

        cells.Clear();
        CoreCell = null;
    }
}