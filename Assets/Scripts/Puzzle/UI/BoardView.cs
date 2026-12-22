using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class BoardView : MonoBehaviour
{
    [Header("Системы")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private BeamRendererUI beamRenderer;

    [Header("Ссылки сетки и кольца")]
    [SerializeField] private HexCellUI cellPrefab;
    [SerializeField] private RectTransform cellsContainer;
    [SerializeField] private OuterRingView outerRingView;

    [Header("Стенки на гранях")]
    [SerializeField] private BoardWallUI wallPrefab;
    [SerializeField] private RectTransform wallsContainer;

    [Header("Модули на доске")]
    [SerializeField] private HexModuleUI modulePrefab;
    [SerializeField] private RectTransform modulesContainer;
    [SerializeField] private RectTransform modulesOpticsContainer;

    private readonly Dictionary<HexCoords, HexCellUI> cells = new();
    private readonly Dictionary<HexCoords, HexModuleUI> spawnedModules = new();
    private readonly List<HexCoords> staleModuleCoordsBuffer = new();
    private readonly List<BoardWallUI> spawnedWalls = new();

    private int lastBuiltVersion = -1;

    public RectTransform ModulesContainer => modulesContainer;
    public float HexRadius { get; private set; } = 60f;
    public bool IsBuilt { get; private set; }

    public event Action<HexModuleUI> OnModulePointerEntered;
    public event Action<HexModuleUI> OnModulePointerExited;
    public event Action<HexModuleUI> OnModuleRightClicked;
    public event Action<HexModuleUI, PointerEventData> OnModuleDragStarted;
    public event Action<HexModuleUI, PointerEventData> OnModuleDragged;
    public event Action<HexModuleUI, PointerEventData> OnModuleDragEnded;

    private void OnEnable()
    {
        if (boardManager == null) return;

        boardManager.EnsureInitialized();

        boardManager.OnBoardRebuilt += HandleBoardRebuilt;
        boardManager.OnModulesChanged += HandleModulesChanged;
        boardManager.OnDraftRecalculated += HandleTraceUpdated;
        boardManager.OnActiveSchemeChanged += HandleTraceUpdated;

        if (!IsBuilt || lastBuiltVersion != boardManager.BuildVersion)
        {
            RebuildFromModel();
        }
        else
        {
            SyncModules();
            SyncBeamsAndTargets();
        }
    }

    private void OnDisable()
    {
        if (boardManager == null) return;

        boardManager.OnBoardRebuilt -= HandleBoardRebuilt;
        boardManager.OnModulesChanged -= HandleModulesChanged;
        boardManager.OnDraftRecalculated -= HandleTraceUpdated;
        boardManager.OnActiveSchemeChanged -= HandleTraceUpdated;
    }

    private void OnDestroy()
    {
        ClearModules();
    }

    public HexModuleUI CreateModulePreview(OpticalModuleSO moduleData, Transform parent, int rotationStep = 0)
    {
        if (modulePrefab == null || moduleData == null || parent == null) return null;

        var instance = Instantiate(modulePrefab, parent);
        instance.name = $"ModulePreview_{moduleData.ModuleType}";
        instance.Setup(moduleData, rotationStep);
        instance.SetPreviewMode(true);
        return instance;
    }

    public Vector3 GetModuleDragScale(RectTransform targetLayer)
    {
        if (modulesContainer == null || targetLayer == null)
            return Vector3.one;

        var containerScale = modulesContainer.lossyScale;
        var layerScale = targetLayer.lossyScale;

        return new Vector3(
            Mathf.Approximately(layerScale.x, 0f) ? 1f : containerScale.x / layerScale.x,
            Mathf.Approximately(layerScale.y, 0f) ? 1f : containerScale.y / layerScale.y,
            1f);
    }

    public bool TryGetCell(HexCoords coords, out HexCellUI cell) =>
        cells.TryGetValue(coords, out cell);

    private void HandleBoardRebuilt() => RebuildFromModel();

    private void HandleModulesChanged() => SyncModules();

    private void HandleTraceUpdated(BeamTraceResult _) => SyncBeamsAndTargets();

    private void RebuildFromModel()
    {
        ClearAll();

        if (boardManager == null || !boardManager.Model.IsBuilt) return;
        if (cellPrefab == null || cellsContainer == null) return;

        var model = boardManager.Model;
        var config = model.Config;
        if (config == null) return;

        HexRadius = Mathf.Max(1f, config.HexRadius);
        var cellSize = new Vector2(
            HexRadius * HexCoords.Sqrt3 * config.CellFillRatio,
            HexRadius * 2f * config.CellFillRatio);

        foreach (var pair in model.Cells)
        {
            var coords = pair.Key;
            var cellType = pair.Value;
            var localPos = coords.ToLocalPosition(HexRadius);

            var cell = Instantiate(cellPrefab, cellsContainer);
            cell.name = $"Hex_{coords.Q}_{coords.R}_{cellType}";
            cell.Initialize(coords, cellType, localPos, cellSize);
            cells[coords] = cell;
        }

        BuildWalls(model.Walls);

        if (outerRingView != null)
            outerRingView.Build(Vector2.zero, model.UnitOuterRingRadius * HexRadius, model.Targets, HexRadius);

        IsBuilt = true;
        lastBuiltVersion = model.BuildVersion;

        SyncModules();
        SyncBeamsAndTargets();
    }

    private void BuildWalls(IReadOnlyList<BoardWallPlacement> walls)
    {
        if (wallPrefab == null || wallsContainer == null || walls == null) return;

        for (var i = 0; i < walls.Count; i++)
        {
            var wall = walls[i];
            var wallUI = Instantiate(wallPrefab, wallsContainer);
            wallUI.name = $"Wall_{wall.CellCoords.Q}_{wall.CellCoords.R}_{wall.Side}_{wall.WallType}";

            var center = wall.Center * HexRadius;
            var thickness = wall.Thickness * HexRadius;

            if (wall.WallType == BoardWallType.Solid)
            {
                wallUI.SetupSolid(center, wall.TangentAngleDeg, wall.TotalLength * HexRadius, thickness);
            }
            else
            {
                wallUI.SetupSlit(
                    center,
                    wall.TangentAngleDeg,
                    wall.PillarLength * HexRadius,
                    wall.PillarOffset * HexRadius,
                    thickness);
            }

            spawnedWalls.Add(wallUI);
        }
    }

    private void SyncModules()
    {
        if (!IsBuilt || boardManager == null) return;

        var placed = boardManager.PlacedModules;

        staleModuleCoordsBuffer.Clear();
        foreach (var pair in spawnedModules)
        {
            if (!placed.TryGetValue(pair.Key, out var record)
                || pair.Value == null
                || pair.Value.ModuleData != record.ModuleData)
            {
                staleModuleCoordsBuffer.Add(pair.Key);
            }
        }

        for (var i = 0; i < staleModuleCoordsBuffer.Count; i++)
        {
            var coords = staleModuleCoordsBuffer[i];
            if (spawnedModules.TryGetValue(coords, out var oldModule))
            {
                UnsubscribeModule(oldModule);
                if (oldModule != null)
                    Destroy(oldModule.gameObject);
            }

            spawnedModules.Remove(coords);
        }

        foreach (var pair in placed)
        {
            var coords = pair.Key;
            var record = pair.Value;
            if (record.ModuleData == null || !cells.TryGetValue(coords, out var cell)) continue;

            if (spawnedModules.TryGetValue(coords, out var existing) && existing != null)
            {
                existing.SetBoardPlacement(coords, cell.BoardLocalPosition, record.RotationStep);
                existing.SetHiddenForDrag(false);
                existing.AttachOpticsToLayer(modulesOpticsContainer);
                continue;
            }

            if (modulePrefab == null || modulesContainer == null) continue;

            var instance = Instantiate(modulePrefab, modulesContainer);
            instance.name = $"Module_{record.ModuleData.ModuleType}";
            instance.Setup(record.ModuleData, record.RotationStep);
            instance.SetBoardPlacement(coords, cell.BoardLocalPosition, record.RotationStep);
            instance.AttachOpticsToLayer(modulesOpticsContainer);

            SubscribeModule(instance);
            spawnedModules[coords] = instance;
        }

        foreach (var pair in cells)
        {
            if (pair.Value != null)
                pair.Value.SetOccupied(placed.ContainsKey(pair.Key));
        }
    }

    private void SyncBeamsAndTargets()
    {
        if (!IsBuilt || boardManager == null) return;

        var draft = boardManager.DraftResult;

        if (beamRenderer != null)
            beamRenderer.Render(draft.Segments, HexRadius, isActiveScheme: !boardManager.HasUnappliedChanges);

        if (outerRingView != null)
            outerRingView.UpdateTargetPowers(draft);
    }

    private void SubscribeModule(HexModuleUI module)
    {
        if (module == null) return;

        module.OnPointerEntered += HandleModulePointerEntered;
        module.OnPointerExited += HandleModulePointerExited;
        module.OnRightClicked += HandleModuleRightClicked;
        module.OnDragStarted += HandleModuleDragStarted;
        module.OnDragged += HandleModuleDragged;
        module.OnDragEnded += HandleModuleDragEnded;
    }

    private void UnsubscribeModule(HexModuleUI module)
    {
        if (module == null) return;

        module.OnPointerEntered -= HandleModulePointerEntered;
        module.OnPointerExited -= HandleModulePointerExited;
        module.OnRightClicked -= HandleModuleRightClicked;
        module.OnDragStarted -= HandleModuleDragStarted;
        module.OnDragged -= HandleModuleDragged;
        module.OnDragEnded -= HandleModuleDragEnded;
    }

    private void HandleModulePointerEntered(HexModuleUI module) => OnModulePointerEntered?.Invoke(module);
    private void HandleModulePointerExited(HexModuleUI module) => OnModulePointerExited?.Invoke(module);
    private void HandleModuleRightClicked(HexModuleUI module) => OnModuleRightClicked?.Invoke(module);
    private void HandleModuleDragStarted(HexModuleUI module, PointerEventData eventData) => OnModuleDragStarted?.Invoke(module, eventData);
    private void HandleModuleDragged(HexModuleUI module, PointerEventData eventData) => OnModuleDragged?.Invoke(module, eventData);
    private void HandleModuleDragEnded(HexModuleUI module, PointerEventData eventData) => OnModuleDragEnded?.Invoke(module, eventData);

    private void ClearModules()
    {
        foreach (var pair in spawnedModules)
        {
            UnsubscribeModule(pair.Value);
            if (pair.Value != null)
                Destroy(pair.Value.gameObject);
        }

        spawnedModules.Clear();
    }

    private void ClearAll()
    {
        ClearModules();

        foreach (var pair in cells)
        {
            if (pair.Value != null)
                Destroy(pair.Value.gameObject);
        }

        cells.Clear();

        for (var i = 0; i < spawnedWalls.Count; i++)
        {
            if (spawnedWalls[i] != null)
                Destroy(spawnedWalls[i].gameObject);
        }

        spawnedWalls.Clear();

        if (outerRingView != null)
            outerRingView.Clear();

        if (beamRenderer != null)
            beamRenderer.Clear();

        IsBuilt = false;
    }
}