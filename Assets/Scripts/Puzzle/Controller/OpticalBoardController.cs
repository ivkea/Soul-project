using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class OpticalBoardController : MonoBehaviour
{
    [Header("Ссылки доски")]
    [SerializeField] private BoardView boardView;
    [SerializeField] private BeamRendererUI beamRenderer;
    [SerializeField] private ModuleInventory inventory;
    [SerializeField] private RectTransform modulesContainer;
    [SerializeField] private RectTransform dragLayer;
    [SerializeField] private HexModuleUI modulePrefab;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;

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

    private HexModuleUI hoveredModule;
    private HexModuleUI activeDraggingModule;
    private HexModuleUI pendingRestoreModule;
    private bool isDraggingFromInventory;

    public float CoreAngleDegrees => coreAngleDegrees;
    public BeamTraceResult DraftResult => draftResult;
    public IReadOnlyList<HexModuleUI> PlacedModules => placedModules;

    public event Action<BeamTraceResult> OnDraftRecalculated;

    private void OnEnable()
    {
        SubscribeRotationInput();

        if (pendingRestoreModule != null)
            StartCoroutine(RestorePendingModuleNextFrame());
    }

    private void Start()
    {
        CacheTargetCells();
        RecalculateDraft();
    }

    private void OnDisable()
    {
        UnsubscribeRotationInput();
        hoveredModule = null;

        if (activeDraggingModule == null) return;

        if (isDraggingFromInventory)
        {
            Destroy(activeDraggingModule.gameObject);
        }
        else
        {
            activeDraggingModule.SetDragging(false);
            pendingRestoreModule = activeDraggingModule;
        }

        activeDraggingModule = null;
        isDraggingFromInventory = false;
    }

    private void OnDestroy()
    {
        for (var i = 0; i < placedModules.Count; i++)
            UnregisterPlacedModule(placedModules[i]);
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

        CancelActiveDrag();

        var targetLayer = GetActiveDragSpace();
        var instance = Instantiate(modulePrefab, targetLayer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Setup(moduleData);
        instance.SetLocalScale(GetModuleDragScale(targetLayer));
        instance.SetDragging(true);
        instance.transform.SetAsLastSibling();
        instance.SetPositionInRect(targetLayer, eventData);

        activeDraggingModule = instance;
        isDraggingFromInventory = true;
        return instance;
    }

    public void UpdateDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module || module == null) return;
        module.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    public void EndDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module) return;
        FinishActiveDrag(eventData);
    }

    public void CancelDragFromInventory(HexModuleUI module)
    {
        if (activeDraggingModule == module)
            CancelActiveDrag();
    }

    public void CancelActiveDrag()
    {
        if (activeDraggingModule == null) return;

        var module = activeDraggingModule;
        var fromInventory = isDraggingFromInventory;

        activeDraggingModule = null;
        isDraggingFromInventory = false;

        if (fromInventory)
        {
            Destroy(module.gameObject);
            return;
        }

        AttachModuleToBoard(module);
        module.SetDragging(false);
        module.SnapToCurrentCell();
        RecalculateDraft();
    }

    public HexModuleUI SpawnModuleOnCell(OpticalModuleSO moduleData, HexCellUI cell, int rotationStep = 0)
    {
        if (modulePrefab == null || modulesContainer == null || moduleData == null) return null;
        if (cell == null || !cell.CanPlaceModule) return null;

        var instance = Instantiate(modulePrefab, modulesContainer);
        instance.name = $"Module_{moduleData.ModuleType}";
        instance.Setup(moduleData, rotationStep);
        instance.SetCell(cell);

        RegisterPlacedModule(instance);
        RecalculateDraft();
        return instance;
    }

    public void RemoveModule(HexModuleUI module, bool returnToInventory = true)
    {
        if (module == null || !placedModules.Remove(module)) return;

        var moduleData = module.ModuleData;

        if (hoveredModule == module) hoveredModule = null;
        if (pendingRestoreModule == module) pendingRestoreModule = null;

        UnregisterPlacedModule(module);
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

    private void FinishActiveDrag(PointerEventData eventData)
    {
        var module = activeDraggingModule;
        var fromInventory = isDraggingFromInventory;

        activeDraggingModule = null;
        isDraggingFromInventory = false;

        if (module == null) return;

        var droppedOnCell = TryGetCellUnderPointer(eventData, out var targetCell);

        if (fromInventory)
        {
            if (droppedOnCell
                && targetCell.CanPlaceModule
                && inventory != null
                && inventory.TryConsume(module.ModuleData))
            {
                AttachModuleToBoard(module);
                module.SetDragging(false);
                module.SetCell(targetCell);
                RegisterPlacedModule(module);
                hoveredModule = module;
                RecalculateDraft();
                return;
            }

            Destroy(module.gameObject);
            return;
        }

        if (droppedOnCell)
        {
            AttachModuleToBoard(module);
            module.SetDragging(false);

            if (targetCell != module.CurrentCell && targetCell.CanPlaceModule)
                module.SetCell(targetCell);
            else
                module.SnapToCurrentCell();

            hoveredModule = module;
            RecalculateDraft();
            return;
        }

        RemoveModule(module, returnToInventory: true);
    }

    private IEnumerator RestorePendingModuleNextFrame()
    {
        yield return null;

        var module = pendingRestoreModule;
        pendingRestoreModule = null;

        if (module == null) yield break;

        AttachModuleToBoard(module);
        module.SnapToCurrentCell();
        RecalculateDraft();
    }

    private void RegisterPlacedModule(HexModuleUI module)
    {
        module.OnPointerEntered += HandleModulePointerEntered;
        module.OnPointerExited += HandleModulePointerExited;
        module.OnRightClicked += HandleModuleRightClicked;
        module.OnDragStarted += HandleModuleDragStarted;
        module.OnDragged += HandleModuleDragged;
        module.OnDragEnded += HandleModuleDragEnded;

        placedModules.Add(module);
    }

    private void UnregisterPlacedModule(HexModuleUI module)
    {
        if (module == null) return;

        module.OnPointerEntered -= HandleModulePointerEntered;
        module.OnPointerExited -= HandleModulePointerExited;
        module.OnRightClicked -= HandleModuleRightClicked;
        module.OnDragStarted -= HandleModuleDragStarted;
        module.OnDragged -= HandleModuleDragged;
        module.OnDragEnded -= HandleModuleDragEnded;
    }

    private void HandleModulePointerEntered(HexModuleUI module) => hoveredModule = module;

    private void HandleModulePointerExited(HexModuleUI module)
    {
        if (hoveredModule == module)
            hoveredModule = null;
    }

    private void HandleModuleRightClicked(HexModuleUI module)
    {
        if (module == null || module.IsDragging) return;

        module.Rotate(1);
        RecalculateDraft();
    }

    private void HandleModuleDragStarted(HexModuleUI module, PointerEventData eventData)
    {
        if (module == null || activeDraggingModule != null) return;

        activeDraggingModule = module;
        isDraggingFromInventory = false;

        MoveModuleToDragLayer(module);
        module.SetDragging(true);
        module.SetPositionInRect(GetActiveDragSpace(), eventData);

        RecalculateDraft();
    }

    private void HandleModuleDragged(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module || module == null) return;
        module.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    private void HandleModuleDragEnded(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module) return;
        FinishActiveDrag(eventData);
    }

    private void SubscribeRotationInput()
    {
        if (rotateClockwiseAction != null && rotateClockwiseAction.action != null)
        {
            rotateClockwiseAction.action.Enable();
            rotateClockwiseAction.action.performed += HandleRotateClockwise;
        }

        if (rotateCounterClockwiseAction != null && rotateCounterClockwiseAction.action != null)
        {
            rotateCounterClockwiseAction.action.Enable();
            rotateCounterClockwiseAction.action.performed += HandleRotateCounterClockwise;
        }
    }

    private void UnsubscribeRotationInput()
    {
        if (rotateClockwiseAction != null && rotateClockwiseAction.action != null)
            rotateClockwiseAction.action.performed -= HandleRotateClockwise;

        if (rotateCounterClockwiseAction != null && rotateCounterClockwiseAction.action != null)
            rotateCounterClockwiseAction.action.performed -= HandleRotateCounterClockwise;
    }

    private void HandleRotateClockwise(InputAction.CallbackContext _) => RotateTargetModule(1);

    private void HandleRotateCounterClockwise(InputAction.CallbackContext _) => RotateTargetModule(-1);

    private void RotateTargetModule(int stepDelta)
    {
        var target = activeDraggingModule != null ? activeDraggingModule : hoveredModule;
        if (target == null) return;

        target.Rotate(stepDelta);

        if (!target.IsDragging)
            RecalculateDraft();
    }

    private RectTransform GetActiveDragSpace() => dragLayer != null ? dragLayer : modulesContainer;

    private void MoveModuleToDragLayer(HexModuleUI module)
    {
        var targetLayer = GetActiveDragSpace();
        if (targetLayer != null && module.transform.parent != targetLayer)
            module.transform.SetParent(targetLayer, worldPositionStays: true);

        module.transform.SetAsLastSibling();
    }

    private void AttachModuleToBoard(HexModuleUI module)
    {
        if (modulesContainer != null && module.transform.parent != modulesContainer)
            module.transform.SetParent(modulesContainer, worldPositionStays: false);

        module.SetLocalScale(Vector3.one);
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