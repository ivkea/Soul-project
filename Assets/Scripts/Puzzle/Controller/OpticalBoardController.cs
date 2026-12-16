using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class OpticalBoardController : MonoBehaviour
{
    [Header("Ссылки доски")]
    [SerializeField] private BoardView boardView;
    [SerializeField] private BeamRendererUI beamRenderer;
    [SerializeField] private ModuleInventory inventory;
    [SerializeField] private RectTransform modulesContainer;
    [SerializeField] private RectTransform dragLayer;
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
    private readonly List<HexModuleUI> placedModules = new();
    private readonly List<PlacedModuleState> moduleStateBuffer = new();
    private readonly List<HexCellUI> cachedTargetCells = new();
    private readonly List<TargetZone> cachedTargetZones = new();

    public float CoreAngleDegrees => coreAngleDegrees;
    public BeamTraceResult DraftResult => draftResult;
    public IReadOnlyList<HexModuleUI> PlacedModules => placedModules;

    public event Action<BeamTraceResult> OnDraftRecalculated;

    private void Start()
    {
        CacheTargetCells();
        RecalculateDraft();
    }

    private void OnDestroy()
    {
        for (var i = 0; i < placedModules.Count; i++)
        {
            var module = placedModules[i];
            if (module == null) continue;

            module.OnStateChanged -= HandleModuleStateChanged;
            module.OnDroppedOutside -= HandleModuleDroppedOutside;
        }
    }

    private void OnValidate()
    {
        coreAngleDegrees = Mathf.Repeat(Mathf.Round(coreAngleDegrees), 360f);
    }

    public void SetCoreAngle(float angleDegrees)
    {
        var snapped = Mathf.Repeat(Mathf.Round(angleDegrees), 360f);
        if (Mathf.Approximately(coreAngleDegrees, snapped)) return;

        coreAngleDegrees = snapped;
        RecalculateDraft();
    }

    public HexModuleUI BeginDragFromInventory(OpticalModuleSO moduleData, PointerEventData eventData)
    {
        if (modulePrefab == null || modulesContainer == null || moduleData == null) return null;
        if (inventory == null || inventory.GetCount(moduleData) <= 0) return null;

        var targetLayer = dragLayer != null ? dragLayer : modulesContainer;
        var instance = Instantiate(modulePrefab, targetLayer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.BeginExternalDrag(modulesContainer, targetLayer, moduleData, GetModuleDragScale(targetLayer), eventData);
        return instance;
    }

    public void EndDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (module == null) return;

        if (TryGetCellUnderPointer(eventData, out var targetCell)
            && targetCell.CanPlaceModule
            && inventory != null
            && inventory.TryConsume(module.ModuleData))
        {
            module.FinishExternalDrag(targetCell);
            RegisterPlacedModule(module);
            RecalculateDraft();
            return;
        }

        Destroy(module.gameObject);
    }

    public void CancelDragFromInventory(HexModuleUI module)
    {
        if (module != null)
            Destroy(module.gameObject);
    }

    public HexModuleUI SpawnModuleOnCell(OpticalModuleSO moduleData, HexCellUI cell, int rotationStep = 0)
    {
        if (modulePrefab == null || modulesContainer == null || moduleData == null) return null;
        if (cell == null || !cell.CanPlaceModule) return null;

        var instance = Instantiate(modulePrefab, modulesContainer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Initialize(modulesContainer, dragLayer, cell, moduleData);

        if (rotationStep != 0)
            instance.Rotate(rotationStep);

        RegisterPlacedModule(instance);
        RecalculateDraft();
        return instance;
    }

    public void RemoveModule(HexModuleUI module, bool returnToInventory = true)
    {
        if (module == null || !placedModules.Remove(module)) return;

        var moduleData = module.ModuleData;

        module.OnStateChanged -= HandleModuleStateChanged;
        module.OnDroppedOutside -= HandleModuleDroppedOutside;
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

        if (beamRenderer != null)
            beamRenderer.Render(draftResult.Segments, isActiveScheme: false);

        UpdateTargetCellVisuals();
        OnDraftRecalculated?.Invoke(draftResult);
    }

    private void RegisterPlacedModule(HexModuleUI module)
    {
        module.OnStateChanged += HandleModuleStateChanged;
        module.OnDroppedOutside += HandleModuleDroppedOutside;
        placedModules.Add(module);
    }

    private Vector3 GetModuleDragScale(RectTransform targetLayer)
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

    private void HandleModuleStateChanged(HexModuleUI _)
    {
        RecalculateDraft();
    }

    private void HandleModuleDroppedOutside(HexModuleUI module)
    {
        RemoveModule(module);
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

    private static bool TryGetCellUnderPointer(PointerEventData eventData, out HexCellUI cell)
    {
        var hovered = eventData.pointerCurrentRaycast.gameObject;
        if (hovered != null && hovered.TryGetComponent(out cell))
            return true;

        cell = null;
        return false;
    }
}