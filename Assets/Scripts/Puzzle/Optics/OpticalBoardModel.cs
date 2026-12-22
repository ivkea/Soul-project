using System;
using System.Collections.Generic;
using UnityEngine;

public class OpticalBoardModel
{
    private const float UnitHexRadius = 1f;

    private readonly BeamTracer2D tracer = new();
    private readonly BeamTraceResult draftResult = new();
    private readonly BeamTraceResult activeResult = new();
    private readonly BoardSchemeSnapshot activeScheme = new();

    private readonly Dictionary<HexCoords, HexCellType> cells = new();
    private readonly Dictionary<HexCoords, PlacedModuleRecord> placedModules = new();
    private readonly List<BoardWallPlacement> walls = new();
    private readonly List<WallSegmentObstacle> wallObstacles = new();
    private readonly List<TargetZone> targets = new();
    private readonly Dictionary<string, TargetZone> targetsById = new();
    private readonly List<PlacedModuleState> moduleStateBuffer = new();
    private readonly HashSet<(int, int, int)> usedEdges = new();

    private HexCoords? draggingModuleCoords;
    private bool isActiveSchemeInitialized;

    public BoardConfigSO Config { get; private set; }
    public int BuildVersion { get; private set; }
    public bool IsBuilt { get; private set; }
    public float CoreAngleDegrees { get; private set; }
    public float UnitOuterRingRadius { get; private set; }
    public bool HasUnappliedChanges { get; private set; }

    public IReadOnlyDictionary<HexCoords, HexCellType> Cells => cells;
    public IReadOnlyDictionary<HexCoords, PlacedModuleRecord> PlacedModules => placedModules;
    public IReadOnlyList<BoardWallPlacement> Walls => walls;
    public IReadOnlyList<WallSegmentObstacle> WallObstacles => wallObstacles;
    public IReadOnlyList<TargetZone> Targets => targets;
    public BeamTraceResult DraftResult => draftResult;
    public BeamTraceResult ActiveResult => activeResult;
    public BoardSchemeSnapshot ActiveScheme => activeScheme;

    public bool Build(BoardConfigSO config)
    {
        ClearAll();
        Config = config;
        if (config == null) return false;

        var gridRadius = config.GridRadius;
        for (var q = -gridRadius; q <= gridRadius; q++)
        {
            var rMin = Mathf.Max(-gridRadius, -q - gridRadius);
            var rMax = Mathf.Min(gridRadius, -q + gridRadius);

            for (var r = rMin; r <= rMax; r++)
            {
                var coords = new HexCoords(q, r);
                cells[coords] = ResolveCellType(coords, config.BlockInnerRing);
            }
        }

        var hexScale = Mathf.Max(1f, config.HexRadius);
        UnitOuterRingRadius = config.OuterRingRadius / hexScale;
        CoreAngleDegrees = SnapAngle(config.InitialCoreAngle);

        BuildWalls(config, hexScale);
        BuildTargets(config, hexScale);

        IsBuilt = cells.ContainsKey(new HexCoords(0, 0));
        if (!IsBuilt) return false;

        BuildVersion++;
        RecalculateDraft();
        CommitDraft(force: true);
        return true;
    }

    public bool TryGetCellType(HexCoords coords, out HexCellType cellType) =>
        cells.TryGetValue(coords, out cellType);

    public bool TryGetPlacedModule(HexCoords coords, out PlacedModuleRecord record) =>
        placedModules.TryGetValue(coords, out record);

    public bool CanPlaceModule(HexCoords coords) =>
        cells.TryGetValue(coords, out var cellType)
        && cellType == HexCellType.Buildable
        && !placedModules.ContainsKey(coords);

    public bool TryGetTarget(string targetId, out TargetZone target)
    {
        if (string.IsNullOrEmpty(targetId))
        {
            target = default;
            return false;
        }

        return targetsById.TryGetValue(targetId, out target);
    }

    public float GetTargetRequiredPower(string targetId)
    {
        if (TryGetTarget(targetId, out var target))
            return target.RequiredPower;

        return Config != null ? Config.DefaultTargetRequiredPower : 50f;
    }

    public bool SetCoreAngle(float angleDegrees)
    {
        if (!IsBuilt) return false;

        var snapped = SnapAngle(angleDegrees);
        if (Mathf.Approximately(CoreAngleDegrees, snapped)) return false;

        CoreAngleDegrees = snapped;
        RecalculateDraft();
        return true;
    }

    public bool SetModuleDragging(HexCoords? coords)
    {
        if (!IsBuilt) return false;

        if (coords.HasValue && !placedModules.ContainsKey(coords.Value))
            coords = null;

        if (Nullable.Equals(draggingModuleCoords, coords)) return false;

        draggingModuleCoords = coords;
        RecalculateDraft();
        return true;
    }

    public bool TryPlaceModule(HexCoords coords, OpticalModuleSO moduleData, int rotationStep)
    {
        if (!IsBuilt || moduleData == null || !CanPlaceModule(coords)) return false;

        placedModules[coords] = new PlacedModuleRecord(coords, moduleData, NormalizeRotationStep(rotationStep));
        RecalculateDraft();
        return true;
    }

    public bool TryMoveModule(HexCoords fromCoords, HexCoords toCoords, int rotationStep)
    {
        if (!IsBuilt || !placedModules.TryGetValue(fromCoords, out var existing)) return false;

        var normalizedRot = NormalizeRotationStep(rotationStep);

        if (fromCoords == toCoords)
        {
            draggingModuleCoords = null;
            placedModules[fromCoords] = new PlacedModuleRecord(fromCoords, existing.ModuleData, normalizedRot);
            RecalculateDraft();
            return true;
        }

        if (!CanPlaceModule(toCoords)) return false;

        draggingModuleCoords = null;
        placedModules.Remove(fromCoords);
        placedModules[toCoords] = new PlacedModuleRecord(toCoords, existing.ModuleData, normalizedRot);
        RecalculateDraft();
        return true;
    }

    public bool TryRotateModule(HexCoords coords, int stepDelta)
    {
        if (!IsBuilt || !placedModules.TryGetValue(coords, out var existing)) return false;

        var nextStep = NormalizeRotationStep(existing.RotationStep + stepDelta);
        if (nextStep == existing.RotationStep) return false;

        placedModules[coords] = new PlacedModuleRecord(coords, existing.ModuleData, nextStep);
        RecalculateDraft();
        return true;
    }

    public bool TryRemoveModule(HexCoords coords, out PlacedModuleRecord removed)
    {
        removed = default;
        if (!IsBuilt || !placedModules.Remove(coords, out removed)) return false;

        if (draggingModuleCoords.HasValue && draggingModuleCoords.Value == coords)
            draggingModuleCoords = null;

        RecalculateDraft();
        return true;
    }

    public void ClearPlacedModules(List<OpticalModuleSO> removedModules = null)
    {
        draggingModuleCoords = null;

        if (removedModules != null)
        {
            foreach (var pair in placedModules)
            {
                if (pair.Value.ModuleData != null)
                    removedModules.Add(pair.Value.ModuleData);
            }
        }

        placedModules.Clear();
    }

    public bool CommitDraft(bool force = false)
    {
        if (!IsBuilt) return false;
        if (!force && isActiveSchemeInitialized && !HasUnappliedChanges) return false;

        if (draggingModuleCoords.HasValue)
        {
            draggingModuleCoords = null;
            RecalculateDraft();
        }

        activeScheme.Capture(CoreAngleDegrees, placedModules);
        isActiveSchemeInitialized = true;
        HasUnappliedChanges = false;
        activeResult.CopyFrom(draftResult);
        return true;
    }

    public bool CanRevertDraft() => IsBuilt && isActiveSchemeInitialized && HasUnappliedChanges;

    public void SetDraftStateDirect(float coreAngleDegrees)
    {
        draggingModuleCoords = null;
        CoreAngleDegrees = SnapAngle(coreAngleDegrees);
    }

    public bool TryPlaceModuleWithoutTrace(HexCoords coords, OpticalModuleSO moduleData, int rotationStep)
    {
        if (!IsBuilt || moduleData == null || !CanPlaceModule(coords)) return false;

        placedModules[coords] = new PlacedModuleRecord(coords, moduleData, NormalizeRotationStep(rotationStep));
        return true;
    }

    public void RecalculateDraft()
    {
        if (!IsBuilt || Config == null) return;

        BuildModuleStateBuffer();

        tracer.Trace(
            Vector2.zero,
            CoreAngleDegrees,
            Config.CoreBasePower,
            UnitOuterRingRadius,
            moduleStateBuffer,
            wallObstacles,
            targets,
            draftResult,
            Config.MaxBounces);

        HasUnappliedChanges = !isActiveSchemeInitialized
            || !activeScheme.Matches(CoreAngleDegrees, placedModules, draggingModuleCoords.HasValue);
    }

    public static int NormalizeRotationStep(int step) => ((step % 6) + 6) % 6;

    private void BuildWalls(BoardConfigSO config, float hexScale)
    {
        var wallConfigs = config.Walls;
        if (wallConfigs == null || wallConfigs.Count == 0) return;

        var apothem = UnitHexRadius * HexCoords.Sqrt3 * 0.5f;
        var totalLength = UnitHexRadius * config.WallLengthScale;
        var thickness = config.WallThickness / hexScale;
        var halfThickness = thickness * 0.5f;
        var minGapMargin = 2f / hexScale;
        var gapWidth = Mathf.Clamp(UnitHexRadius * config.SlitGapRatio, 0f, Mathf.Max(0f, totalLength - minGapMargin));

        for (var i = 0; i < wallConfigs.Count; i++)
        {
            var entry = wallConfigs[i];
            if (entry == null) continue;

            if (!cells.ContainsKey(entry.CellCoords))
            {
                Debug.LogWarning($"[OpticalBoardModel] Стенка ссылается на клетку вне сетки: {entry.CellCoords}.");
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
            var cellCenter = entry.CellCoords.ToLocalPosition(UnitHexRadius);
            var edgeCenter = cellCenter + normal * apothem;

            if (entry.WallType == BoardWallType.Solid)
            {
                wallObstacles.Add(new WallSegmentObstacle(
                    edgeCenter, tangent, normal, totalLength * 0.5f, halfThickness));

                walls.Add(new BoardWallPlacement(
                    entry.CellCoords, entry.Side, entry.WallType,
                    edgeCenter, tangentAngleDeg, totalLength, 0f, 0f, thickness));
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

                walls.Add(new BoardWallPlacement(
                    entry.CellCoords, entry.Side, entry.WallType,
                    edgeCenter, tangentAngleDeg, totalLength, pillarLength, pillarOffset, thickness));
            }
        }
    }

    private void BuildTargets(BoardConfigSO config, float hexScale)
    {
        var targetConfigs = config.OuterTargets;
        if (targetConfigs == null) return;

        for (var i = 0; i < targetConfigs.Count; i++)
        {
            var entry = targetConfigs[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.TargetId)) continue;

            if (targetsById.ContainsKey(entry.TargetId))
            {
                Debug.LogWarning($"[OpticalBoardModel] Дубликат targetId '{entry.TargetId}' в {config.name}.");
                continue;
            }

            var angleRad = entry.AngleDegrees * Mathf.Deg2Rad;
            var center = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * UnitOuterRingRadius;
            var unitHitRadius = entry.ResolveHitRadius(config.DefaultTargetHitRadius) / hexScale;
            var requiredPower = entry.ResolveRequiredPower(config.DefaultTargetRequiredPower);

            var zone = new TargetZone(
                entry.TargetId,
                entry.DisplayName,
                entry.TargetType,
                center,
                unitHitRadius,
                requiredPower);

            targets.Add(zone);
            targetsById[zone.TargetId] = zone;
        }
    }

    private void BuildModuleStateBuffer()
    {
        moduleStateBuffer.Clear();

        foreach (var pair in placedModules)
        {
            var record = pair.Value;
            if (record.ModuleData == null) continue;
            if (draggingModuleCoords.HasValue && draggingModuleCoords.Value == record.Coords) continue;

            moduleStateBuffer.Add(new PlacedModuleState(
                record.Coords,
                record.Coords.ToLocalPosition(UnitHexRadius),
                -record.RotationStep * 60f,
                UnitHexRadius,
                record.ModuleData));
        }
    }

    private void ClearAll()
    {
        cells.Clear();
        placedModules.Clear();
        walls.Clear();
        wallObstacles.Clear();
        targets.Clear();
        targetsById.Clear();
        moduleStateBuffer.Clear();
        usedEdges.Clear();
        draftResult.Clear();
        activeResult.Clear();
        draggingModuleCoords = null;
        isActiveSchemeInitialized = false;
        HasUnappliedChanges = false;
        IsBuilt = false;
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

    private static float SnapAngle(float angle) => Mathf.Repeat(Mathf.Round(angle), 360f);
}