using System;
using System.Collections.Generic;
using UnityEngine;

public class BoardView : MonoBehaviour
{
    [Header("Ссылки сетки и кольца")]
    [SerializeField] private HexCellUI cellPrefab;
    [SerializeField] private RectTransform cellsContainer;
    [SerializeField] private OuterRingView outerRingView;

    [Header("Стенки на гранях")]
    [SerializeField] private BoardWallUI wallPrefab;
    [SerializeField] private RectTransform wallsContainer;

    private readonly Dictionary<HexCoords, HexCellUI> cells = new();
    private readonly List<BoardWallUI> spawnedWalls = new();
    private readonly List<WallSegmentObstacle> wallObstacles = new();
    private readonly HashSet<(int, int, int)> usedEdges = new();

    public IReadOnlyDictionary<HexCoords, HexCellUI> Cells => cells;
    public IReadOnlyList<OuterTargetNodeUI> OuterTargets =>
        outerRingView != null ? outerRingView.Targets : Array.Empty<OuterTargetNodeUI>();
    public IReadOnlyList<WallSegmentObstacle> WallObstacles => wallObstacles;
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

        BuildWalls(config);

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

    private void BuildWalls(BoardConfigSO config)
    {
        var walls = config.Walls;
        if (walls == null || walls.Count == 0) return;

        var apothem = HexRadius * HexCoords.Sqrt3 * 0.5f;
        var totalLength = HexRadius * config.WallLengthScale;
        var thickness = config.WallThickness;
        var halfThickness = thickness * 0.5f;
        var gapWidth = Mathf.Clamp(HexRadius * config.SlitGapRatio, 0f, totalLength - 2f);

        for (var i = 0; i < walls.Count; i++)
        {
            var entry = walls[i];
            if (entry == null) continue;

            if (!cells.TryGetValue(entry.CellCoords, out var cell))
            {
                Debug.LogWarning($"[BoardView] Стенка ссылается на клетку вне сетки: {entry.CellCoords}.", this);
                continue;
            }

            var edgeKey = GetCanonicalEdgeKey(entry.CellCoords, entry.Side);
            if (!usedEdges.Add(edgeKey))
                continue;

            var normalAngleDeg = (int)entry.Side * 60f;
            var normalAngleRad = normalAngleDeg * Mathf.Deg2Rad;
            var normal = new Vector2(Mathf.Cos(normalAngleRad), Mathf.Sin(normalAngleRad));
            var tangent = new Vector2(-normal.y, normal.x);
            var tangentAngleDeg = normalAngleDeg + 90f;
            var edgeCenter = cell.BoardLocalPosition + normal * apothem;

            if (entry.WallType == BoardWallType.Solid)
            {
                wallObstacles.Add(new WallSegmentObstacle(
                    edgeCenter, tangent, normal, totalLength * 0.5f, halfThickness));

                var wallUI = SpawnWallUI(entry);
                if (wallUI != null)
                    wallUI.SetupSolid(edgeCenter, tangentAngleDeg, totalLength, thickness);
            }
            else
            {
                var pillarLength = (totalLength - gapWidth) * 0.5f;
                var pillarHalfLength = pillarLength * 0.5f;
                var pillarOffset = (gapWidth + pillarLength) * 0.5f;

                wallObstacles.Add(new WallSegmentObstacle(
                    edgeCenter - tangent * pillarOffset, tangent, normal, pillarHalfLength, halfThickness));
                wallObstacles.Add(new WallSegmentObstacle(
                    edgeCenter + tangent * pillarOffset, tangent, normal, pillarHalfLength, halfThickness));

                var wallUI = SpawnWallUI(entry);
                if (wallUI != null)
                    wallUI.SetupSlit(edgeCenter, tangentAngleDeg, pillarLength, pillarOffset, thickness);
            }
        }
    }

    private BoardWallUI SpawnWallUI(BoardWallConfig entry)
    {
        if (wallPrefab == null || wallsContainer == null) return null;

        var instance = Instantiate(wallPrefab, wallsContainer);
        instance.name = $"Wall_{entry.CellCoords.Q}_{entry.CellCoords.R}_{entry.Side}_{entry.WallType}";
        spawnedWalls.Add(instance);
        return instance;
    }

    private static (int, int, int) GetCanonicalEdgeKey(HexCoords coords, HexEdgeSide side)
    {
        return side switch
        {
            HexEdgeSide.Left => (coords.Q - 1, coords.R, (int)HexEdgeSide.Right),
            HexEdgeSide.BottomLeft => (coords.Q, coords.R - 1, (int)HexEdgeSide.TopRight),
            HexEdgeSide.BottomRight => (coords.Q + 1, coords.R - 1, (int)HexEdgeSide.TopLeft),
            _ => (coords.Q, coords.R, (int)side)
        };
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

        for (var i = 0; i < spawnedWalls.Count; i++)
        {
            if (spawnedWalls[i] != null)
                Destroy(spawnedWalls[i].gameObject);
        }

        spawnedWalls.Clear();
        wallObstacles.Clear();
        usedEdges.Clear();

        if (outerRingView != null)
            outerRingView.Clear();

        IsBuilt = false;
    }
}