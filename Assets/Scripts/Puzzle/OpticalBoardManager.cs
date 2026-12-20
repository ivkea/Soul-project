using System;
using System.Collections.Generic;
using UnityEngine;

public class OpticalBoardManager : MonoBehaviour
{
    [Header("Ссылки доски")]
    [SerializeField] private BoardView boardView;
    [SerializeField] private BeamRendererUI beamRenderer;
    [SerializeField] private ModuleInventory inventory;
    [SerializeField] private RectTransform modulesContainer;
    [SerializeField] private RectTransform modulesOpticsContainer;
    [SerializeField] private HexModuleUI modulePrefab;

    [Header("Параметры Ядра")]
    [Range(0f, 359f)]
    [SerializeField] private float coreAngleDegrees = 0f;
    [Min(1f)]
    [SerializeField] private float coreBasePower = 100f;
    [Min(1)]
    [SerializeField] private int maxBounces = 24;

    [Header("Зона приёма целей")]
    [Range(0.2f, 0.85f)]
    [SerializeField] private float targetHitRadiusRatio = 0.5f;
    [Min(0f)]
    [SerializeField] private float defaultTargetRequiredPower = 50f;

    private readonly BeamTracer2D tracer = new();
    private readonly BeamTraceResult draftResult = new();
    private readonly BeamTraceResult activeResult = new();
    private readonly BoardSchemeSnapshot activeScheme = new();
    private readonly List<HexModuleUI> placedModules = new();
    private readonly List<PlacedModuleState> moduleStateBuffer = new();
    private readonly List<HexCellUI> cachedTargetCells = new();
    private readonly List<TargetZone> cachedTargetZones = new();

    private bool hasUnappliedChanges;
    private bool isActiveSchemeInitialized;
    private bool isInitialized;

    public RectTransform ModulesContainer => modulesContainer;
    public float CoreAngleDegrees => coreAngleDegrees;
    public float DefaultTargetRequiredPower => defaultTargetRequiredPower;
    public bool HasUnappliedChanges => hasUnappliedChanges;
    public BeamTraceResult DraftResult => draftResult;
    public BeamTraceResult ActiveResult => activeResult;
    public BoardSchemeSnapshot ActiveScheme => activeScheme;
    public IReadOnlyList<HexModuleUI> PlacedModules => placedModules;
    public IReadOnlyList<HexCellUI> TargetCells => cachedTargetCells;

    public event Action OnBeforeSchemeMutation;
    public event Action<HexModuleUI> OnModuleAdded;
    public event Action<HexModuleUI> OnModuleRemoved;
    public event Action<BeamTraceResult> OnDraftRecalculated;
    public event Action<BeamTraceResult> OnActiveSchemeChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnValidate()
    {
        coreAngleDegrees = Mathf.Repeat(Mathf.Round(coreAngleDegrees), 360f);
    }

    public void EnsureInitialized()
    {
        if (isInitialized) return;
        if (boardView == null) return;

        boardView.EnsureGenerated();
        if (boardView.CoreCell == null) return;

        isInitialized = true;
        CacheTargetCells();
        RecalculateDraft();
        CommitDraftInternal(force: true);
    }

    public void SetCoreAngle(float angleDegrees)
    {
        EnsureInitialized();

        var snapped = Mathf.Repeat(Mathf.Round(angleDegrees), 360f);
        if (Mathf.Approximately(coreAngleDegrees, snapped)) return;

        coreAngleDegrees = snapped;
        RecalculateDraft();
    }

    public void CommitDraft()
    {
        EnsureInitialized();
        CommitDraftInternal(force: false);
    }

    public void RevertDraftToActive()
    {
        EnsureInitialized();
        if (!isActiveSchemeInitialized || !hasUnappliedChanges) return;

        OnBeforeSchemeMutation?.Invoke();
        ClearPlacedModulesInternal(returnToInventory: true);

        coreAngleDegrees = activeScheme.CoreAngleDegrees;

        var records = activeScheme.Modules;
        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            if (record.ModuleData == null || boardView == null) continue;
            if (!boardView.TryGetCell(record.Coords, out var cell) || !cell.CanPlaceModule) continue;
            if (inventory != null && !inventory.TryConsume(record.ModuleData)) continue;

            SpawnModuleOnCellInternal(record.ModuleData, cell, record.RotationStep);
        }

        RecalculateDraft();
    }

    public void ClearDraftBoard()
    {
        EnsureInitialized();
        OnBeforeSchemeMutation?.Invoke();
        if (placedModules.Count == 0) return;

        ClearPlacedModulesInternal(returnToInventory: true);
        RecalculateDraft();
    }

    public bool HasModuleInInventory(OpticalModuleSO moduleData) =>
        moduleData != null && inventory != null && inventory.GetCount(moduleData) > 0;

    public HexModuleUI CreateModulePreview(OpticalModuleSO moduleData, Transform parent)
    {
        if (modulePrefab == null || moduleData == null || parent == null) return null;

        var instance = Instantiate(modulePrefab, parent);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Setup(moduleData);
        return instance;
    }

    public bool TryPlaceDraggedFromInventory(HexModuleUI module, HexCellUI targetCell)
    {
        EnsureInitialized();
        if (module == null || targetCell == null || !targetCell.CanPlaceModule) return false;
        if (inventory == null || !inventory.TryConsume(module.ModuleData)) return false;

        AttachModuleToContainer(module);
        module.SetDragging(false);
        module.SetCell(targetCell);
        module.AttachOpticsToLayer(modulesOpticsContainer);

        placedModules.Add(module);
        OnModuleAdded?.Invoke(module);

        RecalculateDraft();
        return true;
    }

    public void CompleteModuleMove(HexModuleUI module, HexCellUI targetCell)
    {
        EnsureInitialized();
        if (module == null) return;

        AttachModuleToContainer(module);
        module.SetDragging(false);

        if (targetCell != null && targetCell != module.CurrentCell && targetCell.CanPlaceModule)
            module.SetCell(targetCell);
        else
            module.SnapToCurrentCell();

        module.AttachOpticsToLayer(modulesOpticsContainer);
        RecalculateDraft();
    }

    public void ReturnModuleToCurrentCell(HexModuleUI module, bool recalculate = true)
    {
        if (module == null) return;

        AttachModuleToContainer(module);
        module.SetDragging(false);
        module.SnapToCurrentCell();
        module.AttachOpticsToLayer(modulesOpticsContainer);

        if (recalculate)
            RecalculateDraft();
    }

    public void RemoveModule(HexModuleUI module, bool returnToInventory = true)
    {
        if (module == null || !placedModules.Remove(module)) return;

        var moduleData = module.ModuleData;

        OnModuleRemoved?.Invoke(module);
        module.DetachFromCell();
        Destroy(module.gameObject);

        RecalculateDraft();

        if (returnToInventory && inventory != null && moduleData != null)
            inventory.Return(moduleData);
    }

    public void RecalculateDraft()
    {
        if (boardView == null || boardView.CoreCell == null) return;

        BuildPlacedModules();

        tracer.Trace(
            boardView.CoreCell.BoardLocalPosition,
            coreAngleDegrees,
            coreBasePower,
            boardView.BoardOuterRadius,
            moduleStateBuffer,
            cachedTargetZones,
            draftResult,
            maxBounces);

        hasUnappliedChanges = !isActiveSchemeInitialized || !activeScheme.Matches(coreAngleDegrees, placedModules);

        if (beamRenderer != null)
            beamRenderer.Render(draftResult.Segments, isActiveScheme: !hasUnappliedChanges);

        UpdateTargetCellVisuals();
        OnDraftRecalculated?.Invoke(draftResult);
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

    private void CommitDraftInternal(bool force)
    {
        if (!force && isActiveSchemeInitialized && !hasUnappliedChanges) return;

        OnBeforeSchemeMutation?.Invoke();

        if (boardView == null || boardView.CoreCell == null) return;

        activeScheme.Capture(coreAngleDegrees, placedModules);
        isActiveSchemeInitialized = true;
        hasUnappliedChanges = false;

        activeResult.CopyFrom(draftResult);

        if (beamRenderer != null)
            beamRenderer.Render(draftResult.Segments, isActiveScheme: true);

        UpdateTargetCellVisuals();
        OnActiveSchemeChanged?.Invoke(activeResult);
        OnDraftRecalculated?.Invoke(draftResult);
    }

    private HexModuleUI SpawnModuleOnCellInternal(OpticalModuleSO moduleData, HexCellUI cell, int rotationStep)
    {
        if (modulePrefab == null || modulesContainer == null || moduleData == null) return null;
        if (cell == null || !cell.CanPlaceModule) return null;

        var instance = Instantiate(modulePrefab, modulesContainer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Setup(moduleData, rotationStep);
        instance.SetCell(cell);
        instance.AttachOpticsToLayer(modulesOpticsContainer);

        placedModules.Add(instance);
        OnModuleAdded?.Invoke(instance);
        return instance;
    }

    private void ClearPlacedModulesInternal(bool returnToInventory)
    {
        for (var i = placedModules.Count - 1; i >= 0; i--)
        {
            var module = placedModules[i];
            if (module == null) continue;

            var moduleData = module.ModuleData;
            OnModuleRemoved?.Invoke(module);
            module.DetachFromCell();
            Destroy(module.gameObject);

            if (returnToInventory && inventory != null && moduleData != null)
                inventory.Return(moduleData);
        }

        placedModules.Clear();
    }

    private void AttachModuleToContainer(HexModuleUI module)
    {
        if (modulesContainer != null && module.transform.parent != modulesContainer)
            module.transform.SetParent(modulesContainer, worldPositionStays: false);

        module.SetLocalScale(Vector3.one);
    }

    private void CacheTargetCells()
    {
        cachedTargetCells.Clear();
        if (boardView == null) return;

        foreach (var pair in boardView.Cells)
        {
            var cell = pair.Value;
            if (cell == null) continue;

            if (cell.CellType == HexCellType.NightmareTarget || cell.CellType == HexCellType.LightSourceTarget)
                cachedTargetCells.Add(cell);
        }

        RebuildTargetZones();
    }

    private void RebuildTargetZones()
    {
        cachedTargetZones.Clear();
        if (boardView == null) return;

        var hitRadius = boardView.HexRadius * targetHitRadiusRatio;

        for (var i = 0; i < cachedTargetCells.Count; i++)
        {
            var cell = cachedTargetCells[i];
            if (cell == null) continue;

            cachedTargetZones.Add(new TargetZone(
                cell.Coords,
                cell.CellType,
                cell.BoardLocalPosition,
                hitRadius));
        }
    }

    private void BuildPlacedModules()
    {
        moduleStateBuffer.Clear();
        var hexRadius = boardView.HexRadius;

        for (var i = 0; i < placedModules.Count; i++)
        {
            var module = placedModules[i];
            if (module == null || module.IsDragging || module.CurrentCell == null || module.ModuleData == null)
                continue;

            moduleStateBuffer.Add(new PlacedModuleState(
                module.CurrentCell.Coords,
                module.CurrentCell.BoardLocalPosition,
                module.RotationAngle,
                hexRadius,
                module.ModuleData));
        }
    }

    private void UpdateTargetCellVisuals()
    {
        for (var i = 0; i < cachedTargetCells.Count; i++)
        {
            var cell = cachedTargetCells[i];
            if (cell == null) continue;

            var receivedPower = draftResult.GetTargetPower(cell.Coords);
            cell.SetTargetPowered(receivedPower >= defaultTargetRequiredPower);
        }
    }
}