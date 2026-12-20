using System;
using System.Collections.Generic;
using UnityEngine;

public class BoardView : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private HexCellUI cellPrefab;
    [SerializeField] private RectTransform cellsContainer;
    [SerializeField] private OuterRingView outerRingView;

    private readonly Dictionary<HexCoords, HexCellUI> cells = new();

    public IReadOnlyDictionary<HexCoords, HexCellUI> Cells => cells;
    public IReadOnlyList<OuterTargetNodeUI> OuterTargets =>
        outerRingView != null ? outerRingView.Targets : Array.Empty<OuterTargetNodeUI>();
    public HexCellUI CoreCell { get; private set; }
    public float HexRadius { get; private set; } = 60f;
    public float OuterRingRadius { get; private set; } = 360f;
    public bool IsBuilt { get; private set; }

    public void Build(BoardConfigSO config)
    {
        Clear();

        if (config == null || cellPrefab == null || cellsContainer == null) return;

        var gridRadius = config.GridRadius;
        HexRadius = config.HexRadius;
        OuterRingRadius = config.OuterRingRadius;

        var cellSize = new Vector2(
            HexRadius * HexCoords.Sqrt3 * config.CellFillRatio,
            HexRadius * 2f * config.CellFillRatio);

        for (var q = -gridRadius; q <= gridRadius; q++)
        {
            var rMin = Mathf.Max(-gridRadius, -q - gridRadius);
            var rMax = Mathf.Min(gridRadius, -q + gridRadius);

            for (var r = rMin; r <= rMax; r++)
            {
                var coords = new HexCoords(q, r);
                var cellType = ResolveCellType(coords, config.BlockInnerRing);
                var localPos = coords.ToLocalPosition(HexRadius);

                var cell = Instantiate(cellPrefab, cellsContainer);
                cell.name = $"Hex_{q}_{r}_{cellType}";
                cell.Initialize(coords, cellType, localPos, cellSize);

                cells[coords] = cell;

                if (cellType == HexCellType.Core)
                    CoreCell = cell;
            }
        }

        if (outerRingView != null && CoreCell != null)
            outerRingView.Build(config, CoreCell.BoardLocalPosition);

        IsBuilt = CoreCell != null;
    }

    public bool TryGetCell(HexCoords coords, out HexCellUI cell) =>
        cells.TryGetValue(coords, out cell);

    public bool TryGetOuterTarget(string targetId, out OuterTargetNodeUI node)
    {
        if (outerRingView != null)
            return outerRingView.TryGetTarget(targetId, out node);

        node = null;
        return false;
    }

    private static HexCellType ResolveCellType(HexCoords coords, bool blockInnerRing)
    {
        var dist = coords.DistanceFromCenter;

        if (dist == 0)
            return HexCellType.Core;

        if (blockInnerRing && dist == 1)
            return HexCellType.Blocked;

        return HexCellType.Buildable;
    }

    private void Clear()
    {
        foreach (var pair in cells)
        {
            if (pair.Value != null)
                Destroy(pair.Value.gameObject);
        }

        cells.Clear();
        CoreCell = null;

        if (outerRingView != null)
            outerRingView.Clear();

        IsBuilt = false;
    }
}