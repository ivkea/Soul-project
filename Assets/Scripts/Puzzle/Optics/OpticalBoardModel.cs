using System;
using System.Collections.Generic;
using UnityEngine;

public class OpticalBoardModel
{
    private const float UnitHexRadius = 1f;

    private static readonly float[][] EmitterRigOffsets =
    {
        new[] { 0f },
        new[] { 0f, 180f },
        new[] { 0f, 120f, 240f },
        new[] { 0f, 60f, 180f, 240f }
    };

    private readonly BeamTracer2D tracer = new();
    private readonly BeamTraceResult draftResult = new();
    private readonly BeamTraceResult activeResult = new();
    private readonly BoardSchemeSnapshot activeScheme = new();

    private readonly Dictionary<HexCoords, HexCellType> cells = new();
    private readonly Dictionary<HexCoords, PlacedModuleRecord> placedModules = new();
    private readonly List<BoardWallPlacement> walls = new();
    private readonly List<WallSegmentObstacle> wallObstacles = new();
    private readonly List<Vector2> overgrownBlockers = new();
    private readonly List<TargetZone> targets = new();
    private readonly Dictionary<string, TargetZone> targetsById = new();
    private readonly List<PlacedModuleState> moduleStateBuffer = new();
    private readonly List<float> activeEmitterAnglesBuffer = new(4);
    private readonly HashSet<(int, int, int)> usedEdges = new();

    private HexCoords? draggingModuleCoords;
    private bool isActiveSchemeInitialized;

    public BoardConfigSO Config { get; private set; }
    public int BuildVersion { get; private set; }
    public bool IsBuilt { get; private set; }
    public float CoreAngleDegrees { get; private set; }
    public int UnlockedEmittersCount { get; private set; } = 1;
    public int MutedEmitterMask { get; private set; }
    public int ClearedRootsCount { get; private set; }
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

    public bool Build(BoardConfigSO config, int? unlockedEmittersOverride = null, int clearedRoots = 0)
    {
        ClearAll();
        Config = config;
        if (config == null) return false;

        ClearedRootsCount = Mathf.Max(0, clearedRoots);
        UnlockedEmittersCount = Mathf.Clamp(
            unlockedEmittersOverride ?? config.DefaultUnlockedEmitters,
            1,
            EmitterRigOffsets.Length);
        MutedEmitterMask = 0;

        RebuildCellsAndOvergrown(config);

        var hexScale = Mathf.Max(1f, config.HexRadius);
        UnitOuterRingRadius = config.OuterRingRadius / hexScale;
        CoreAngleDegrees = SnapCoreAngle(config.InitialCoreAngle);

        BuildWalls(config, hexScale);
        BuildTargets(config, hexScale);

        IsBuilt = cells.ContainsKey(new HexCoords(0, 0));
        if (!IsBuilt) return false;

        BuildVersion++;
        RecalculateDraft();
        CommitDraft(force: true);
        return true;
    }

    public bool SetUnlockedEmittersCount(int count)
    {
        if (!IsBuilt) return false;

        var clamped = Mathf.Clamp(count, 1, EmitterRigOffsets.Length);
        if (UnlockedEmittersCount == clamped) return false;

        UnlockedEmittersCount = clamped;
        MutedEmitterMask &= (1 << UnlockedEmittersCount) - 1;
        RecalculateDraft();
        return true;
    }

    public bool IsEmitterMuted(int emitterIndex)
    {
        if (emitterIndex < 0 || emitterIndex >= UnlockedEmittersCount)
            return true;

        return (MutedEmitterMask & (1 << emitterIndex)) != 0;
    }

    public bool ToggleEmitterMuted(int emitterIndex)
    {
        if (!IsBuilt || emitterIndex < 0 || emitterIndex >= UnlockedEmittersCount)
            return false;

        MutedEmitterMask ^= 1 << emitterIndex;
        RecalculateDraft();
        return true;
    }

    public bool SetClearedRootsCount(int clearedRoots)
    {
        if (!IsBuilt || Config == null) return false;

        var clamped = Mathf.Max(0, clearedRoots);
        if (ClearedRootsCount == clamped) return false;

        ClearedRootsCount = clamped;
        RebuildCellsAndOvergrown(Config);
        BuildVersion++;
        RecalculateDraft();
        return true;
    }

    public bool TryGetCellType(HexCoords coords, out HexCellType cellType) =>
        cells.TryGetValue(coords, out cellType);

    public bool TryGetPlacedModule(HexCoords coords, out PlacedModuleRecord record) =>
        placedModules.TryGetValue(coords, out record);

    public bool CanPlaceModule(HexCoords coords, OpticalModuleSO moduleData = null, HexCoords? ignoredCoords = null)
    {
        if (!cells.TryGetValue(coords, out var cellType) || cellType != HexCellType.Buildable)
            return false;

        if (placedModules.ContainsKey(coords) && (!ignoredCoords.HasValue || ignoredCoords.Value != coords))
            return false;

        if (moduleData != null && moduleData.DisallowAdjacentSameType)
        {
            foreach (var pair in placedModules)
            {
                if (ignoredCoords.HasValue && pair.Key == ignoredCoords.Value)
                    continue;

                if (draggingModuleCoords.HasValue && pair.Key == draggingModuleCoords.Value)
                    continue;

                if (pair.Value.ModuleData != null
                    && pair.Value.ModuleData.ModuleType == moduleData.ModuleType
                    && pair.Key.IsAdjacentTo(coords))
                {
                    return false;
                }
            }
        }

        return true;
    }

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

    public float CalculateTotalCondenserPower(BeamTraceResult traceResult)
    {
        if (traceResult == null) return 0f;

        var total = 0f;
        for (var i = 0; i < targets.Count; i++)
        {
            var zone = targets[i];
            if (zone.TargetType != OuterTargetType.LightCondenser) continue;

            total += zone.GetEffectivePower(traceResult.GetTargetPower(zone.TargetId));
        }

        return total;
    }

    public int CalculatePureLightYield(BeamTraceResult traceResult)
    {
        if (Config == null || traceResult == null) return 0;

        var effectivePower = CalculateTotalCondenserPower(traceResult);
        return Mathf.RoundToInt(effectivePower * Config.PureLightPerPowerUnit);
    }

    public bool SetCoreAngle(float angleDegrees)
    {
        if (!IsBuilt) return false;

        var snapped = SnapCoreAngle(angleDegrees);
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
        if (!IsBuilt || moduleData == null || !CanPlaceModule(coords, moduleData)) return false;

        placedModules[coords] = new PlacedModuleRecord(coords, moduleData, moduleData.NormalizeRotationStep(rotationStep));
        RecalculateDraft();
        return true;
    }

    public bool TryMoveModule(HexCoords fromCoords, HexCoords toCoords, int rotationStep)
    {
        if (!IsBuilt || !placedModules.TryGetValue(fromCoords, out var existing)) return false;

        var normalizedRot = existing.ModuleData != null
            ? existing.ModuleData.NormalizeRotationStep(rotationStep)
            : NormalizeRotationStep(rotationStep);

        if (fromCoords == toCoords)
        {
            draggingModuleCoords = null;
            placedModules[fromCoords] = new PlacedModuleRecord(fromCoords, existing.ModuleData, normalizedRot);
            RecalculateDraft();
            return true;
        }

        if (!CanPlaceModule(toCoords, existing.ModuleData, ignoredCoords: fromCoords))
            return false;

        draggingModuleCoords = null;
        placedModules.Remove(fromCoords);
        placedModules[toCoords] = new PlacedModuleRecord(toCoords, existing.ModuleData, normalizedRot);
        RecalculateDraft();
        return true;
    }

    public bool TryRotateModule(HexCoords coords, int stepDelta)
    {
        if (!IsBuilt || !placedModules.TryGetValue(coords, out var existing)) return false;
        if (existing.ModuleData == null || !existing.ModuleData.CanRotate) return false;

        var nextStep = existing.ModuleData.NormalizeRotationStep(existing.RotationStep + stepDelta);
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

        activeScheme.Capture(CoreAngleDegrees, MutedEmitterMask, placedModules);
        isActiveSchemeInitialized = true;
        HasUnappliedChanges = false;
        activeResult.CopyFrom(draftResult);
        return true;
    }

    public bool CanRevertDraft() => IsBuilt && isActiveSchemeInitialized && HasUnappliedChanges;

    public void SetDraftStateDirect(float coreAngleDegrees, int mutedEmitterMask)
    {
        draggingModuleCoords = null;
        CoreAngleDegrees = SnapCoreAngle(coreAngleDegrees);
        MutedEmitterMask = mutedEmitterMask & ((1 << UnlockedEmittersCount) - 1);
    }

    public bool TryPlaceModuleWithoutTrace(HexCoords coords, OpticalModuleSO moduleData, int rotationStep)
    {
        if (!IsBuilt || moduleData == null || !CanPlaceModule(coords, moduleData)) return false;

        placedModules[coords] = new PlacedModuleRecord(coords, moduleData, moduleData.NormalizeRotationStep(rotationStep));
        return true;
    }

    public void RecalculateDraft()
    {
        if (!IsBuilt || Config == null) return;

        BuildModuleStateBuffer();
        BuildActiveEmitterAngles();

        tracer.Trace(
            Vector2.zero,
            activeEmitterAnglesBuffer,
            Config.CoreBasePower,
            UnitOuterRingRadius,
            moduleStateBuffer,
            wallObstacles,
            overgrownBlockers,
            targets,
            draftResult,
            Config.MaxBounces);

        HasUnappliedChanges = !isActiveSchemeInitialized
            || !activeScheme.Matches(CoreAngleDegrees, MutedEmitterMask, placedModules, draggingModuleCoords.HasValue);
    }

    public static int NormalizeRotationStep(int step, int stepCount = 6)
    {
        var count = Mathf.Max(1, stepCount);
        return ((step % count) + count) % count;
    }

    public static float SnapCoreAngle(float angle)
    {
        var wrapped = Mathf.Repeat(angle, 360f);
        return Mathf.Repeat(Mathf.Round(wrapped / 60f) * 60f, 360f);
    }

    private void RebuildCellsAndOvergrown(BoardConfigSO config)
    {
        cells.Clear();
        overgrownBlockers.Clear();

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

        var overgrownList = config.OvergrownCells;
        if (overgrownList == null) return;

        for (var i = 0; i < overgrownList.Count; i++)
        {
            var entry = overgrownList[i];
            if (entry == null || ClearedRootsCount >= entry.UnlockAtClearedRoots) continue;
            if (!cells.TryGetValue(entry.CellCoords, out var existingType) || existingType != HexCellType.Buildable)
                continue;

            cells[entry.CellCoords] = HexCellType.Overgrown;
            if (entry.BlockBeams)
                overgrownBlockers.Add(entry.CellCoords.ToLocalPosition(UnitHexRadius));
        }
    }

    private void BuildActiveEmitterAngles()
    {
        activeEmitterAnglesBuffer.Clear();
        var offsets = EmitterRigOffsets[Mathf.Clamp(UnlockedEmittersCount - 1, 0, EmitterRigOffsets.Length - 1)];

        for (var i = 0; i < offsets.Length; i++)
        {
            if ((MutedEmitterMask & (1 << i)) != 0)
                continue;

            activeEmitterAnglesBuffer.Add(SnapCoreAngle(CoreAngleDegrees + offsets[i]));
        }
    }

    private void BuildWalls(BoardConfigSO config, float hexScale)
    {
        var wallConfigs = config.Walls;
        if (wallConfigs == null || wallConfigs.Count == 0) return;

        var apothem = UnitHexRadius * HexCoords.Sqrt3 * 0.5f;
        var totalLength = UnitHexRadius * config.WallLengthScale;
        var thickness = config.WallThickness / hexScale;
        var halfThickness = thickness * 0.5f;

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

            //на дискретной 60° сетке все стены глухие
            wallObstacles.Add(new WallSegmentObstacle(
                edgeCenter, tangent, normal, totalLength * 0.5f, halfThickness));

            walls.Add(new BoardWallPlacement(
                entry.CellCoords, entry.Side, BoardWallType.Solid,
                edgeCenter, tangentAngleDeg, totalLength, 0f, 0f, thickness));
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
            var maxCapacity = entry.ResolveMaxPowerCapacity();

            var zone = new TargetZone(
                entry.TargetId,
                entry.DisplayName,
                entry.TargetType,
                center,
                unitHitRadius,
                requiredPower,
                maxCapacity);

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
                record.ModuleData.GetRotationAngle(record.RotationStep),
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
        overgrownBlockers.Clear();
        targets.Clear();
        targetsById.Clear();
        moduleStateBuffer.Clear();
        activeEmitterAnglesBuffer.Clear();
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
}