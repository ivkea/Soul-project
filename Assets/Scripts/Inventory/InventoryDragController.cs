using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class InventoryDragController : MonoBehaviour, ICancelHandler
{
    private readonly struct SwapRecord
    {
        public InventoryItemInstance PlacedItem { get; }
        public InventoryContainer PlacedContainer { get; }
        public InventoryGrid PlacedGrid { get; }
        public Vector2Int DisplacedOrigin { get; }
        public int DisplacedRotation { get; }
        public InventoryContainer PreviousOriginContainer { get; }
        public InventoryGrid PreviousOriginGrid { get; }
        public Vector2Int PreviousOriginPos { get; }
        public int PreviousOriginRotation { get; }

        public SwapRecord(
            InventoryItemInstance placedItem,
            InventoryContainer placedContainer,
            InventoryGrid placedGrid,
            Vector2Int displacedOrigin,
            int displacedRotation,
            InventoryContainer previousOriginContainer,
            InventoryGrid previousOriginGrid,
            Vector2Int previousOriginPos,
            int previousOriginRotation)
        {
            PlacedItem = placedItem;
            PlacedContainer = placedContainer;
            PlacedGrid = placedGrid;
            DisplacedOrigin = displacedOrigin;
            DisplacedRotation = displacedRotation;
            PreviousOriginContainer = previousOriginContainer;
            PreviousOriginGrid = previousOriginGrid;
            PreviousOriginPos = previousOriginPos;
            PreviousOriginRotation = previousOriginRotation;
        }
    }

    [Header("Ссылки")]
    [SerializeField] private UIWindowManager windowManager;
    [SerializeField] private RectTransform dragLayer;
    [SerializeField] private InventoryDragGhostUI dragGhost;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;
    [Tooltip("Опционально: например UI/RightClick для поворота правой кнопкой во время перетаскивания.")]
    [SerializeField] private InputActionReference secondaryRotateAction;
    [Tooltip("Модификатор быстрого переноса/продажи (например, Player/Sprint — Left Shift).")]
    [SerializeField] private InputActionReference quickTransferModifierAction;

    [Header("Параметры перетаскивания")]
    [Min(2f)]
    [SerializeField] private float dragThresholdPixels = 10f;

    private readonly List<InventoryGridView> registeredViews = new();
    private readonly Dictionary<InventoryGridView, InventoryContainer> viewOwners = new();
    private readonly List<IInventoryDropTarget> externalDropTargets = new();
    private readonly List<IInventoryQuickActionHandler> quickActionHandlers = new();
    private readonly Stack<SwapRecord> swapHistory = new();
    private readonly List<Vector2Int> shapeBuffer = new(16);
    private readonly InventoryGridHighlightPresenter highlightPresenter = new();

    private RotationInputBinding rotationInput;
    private Canvas rootCanvas;

    private InventoryItemInstance heldItem;
    private InventoryContainer originContainer;
    private InventoryGrid originGrid;
    private Vector2Int originPos;
    private int originRotation;
    private int heldRotation;
    private Vector2Int grabOffset;

    private bool pickedUpOnCurrentPress;
    private bool hasDraggedPastThreshold;
    private Vector2 pickupScreenPos;

    public bool IsHoldingItem => heldItem != null;
    public InventoryItemInstance HeldItem => heldItem;
    public bool AllowDiscardOutside { get; set; }

    public event Action<ItemSO, int> OnItemOverflowed;
    public event Action<ItemSO, int> OnItemDiscarded;

    private void Awake()
    {
        if (dragLayer != null)
            rootCanvas = dragLayer.GetComponentInParent<Canvas>();

        rotationInput = new RotationInputBinding(
            rotateClockwiseAction,
            rotateCounterClockwiseAction,
            RotateHeldItem,
            secondaryRotateAction);
    }

    private void OnEnable()
    {
        if (windowManager != null)
            windowManager.RegisterCancelHandler(this);

        if (quickTransferModifierAction != null && quickTransferModifierAction.action != null)
            quickTransferModifierAction.action.Enable();

        rotationInput?.Enable();
    }

    private void OnDisable()
    {
        CancelActiveDrag();
        highlightPresenter.ResetPreview();
        rotationInput?.Disable();

        if (windowManager != null)
            windowManager.UnregisterCancelHandler(this);
    }

    private void Update()
    {
        if (!IsHoldingItem || Mouse.current == null) return;

        var mousePos = Mouse.current.position.ReadValue();

        if (pickedUpOnCurrentPress && !hasDraggedPastThreshold
            && (mousePos - pickupScreenPos).sqrMagnitude >= dragThresholdPixels * dragThresholdPixels)
        {
            hasDraggedPastThreshold = true;
        }

        var eventCam = GetEventCamera();
        if (dragGhost != null)
            dragGhost.UpdatePosition(dragLayer, mousePos, eventCam);

        UpdateHeldPreview(mousePos, eventCam, forceRefresh: false);
    }

    public void RegisterGridView(InventoryGridView view, InventoryContainer ownerContainer = null)
    {
        if (view == null) return;

        if (ownerContainer != null)
            viewOwners[view] = ownerContainer;

        if (registeredViews.Contains(view)) return;

        registeredViews.Add(view);
        view.OnPointerEnteredGrid += HandleGridPointerEnter;
        view.OnPointerExitedGrid += HandleGridPointerExit;
        view.OnPointerMovedInGrid += HandleGridPointerMove;
        view.OnPointerDownInGrid += HandleGridPointerDown;
        view.OnPointerUpInGrid += HandleGridPointerUp;
    }

    public void UnregisterGridView(InventoryGridView view)
    {
        if (view == null || !registeredViews.Remove(view)) return;

        view.OnPointerEnteredGrid -= HandleGridPointerEnter;
        view.OnPointerExitedGrid -= HandleGridPointerExit;
        view.OnPointerMovedInGrid -= HandleGridPointerMove;
        view.OnPointerDownInGrid -= HandleGridPointerDown;
        view.OnPointerUpInGrid -= HandleGridPointerUp;

        highlightPresenter.HandleViewUnregistered(view);

        if (IsHoldingItem && (view.Grid == originGrid || registeredViews.Count == 0))
            CancelActiveDrag();

        viewOwners.Remove(view);
    }

    public void RegisterExternalDropTarget(IInventoryDropTarget target)
    {
        if (target != null && !externalDropTargets.Contains(target))
            externalDropTargets.Add(target);
    }

    public void UnregisterExternalDropTarget(IInventoryDropTarget target)
    {
        if (target != null)
            externalDropTargets.Remove(target);
    }

    public void RegisterQuickActionHandler(IInventoryQuickActionHandler handler)
    {
        if (handler != null && !quickActionHandlers.Contains(handler))
            quickActionHandlers.Add(handler);
    }

    public void UnregisterQuickActionHandler(IInventoryQuickActionHandler handler)
    {
        if (handler != null)
            quickActionHandlers.Remove(handler);
    }

    public InventoryItemInstance ConsumeHeldItem()
    {
        if (!IsHoldingItem) return null;

        var consumed = heldItem;
        swapHistory.Clear();
        ClearHeldState();
        return consumed;
    }

    public bool TryConsumeCancel()
    {
        if (!IsHoldingItem) return false;

        CancelActiveDrag();
        return true;
    }

    public void CancelActiveDrag()
    {
        if (!IsHoldingItem) return;

        var itemToRestore = heldItem;
        var targetContainer = originContainer;
        var targetGrid = originGrid;
        var targetPos = originPos;
        var targetRot = originRotation;

        ClearHeldState();

        if (swapHistory.Count == 0)
        {
            RestoreSingleItem(itemToRestore, targetContainer, targetGrid, targetPos, targetRot);
            return;
        }

        while (swapHistory.Count > 0)
        {
            var record = swapHistory.Pop();
            record.PlacedGrid?.Remove(record.PlacedItem);
            RestoreSingleItem(
                itemToRestore,
                record.PlacedContainer,
                record.PlacedGrid,
                record.DisplacedOrigin,
                record.DisplacedRotation);

            itemToRestore = record.PlacedItem;
            targetContainer = record.PreviousOriginContainer;
            targetGrid = record.PreviousOriginGrid;
            targetPos = record.PreviousOriginPos;
            targetRot = record.PreviousOriginRotation;
        }

        RestoreSingleItem(itemToRestore, targetContainer, targetGrid, targetPos, targetRot);
    }

    private void HandleGridPointerEnter(InventoryGridView view, PointerEventData eventData)
    {
        if (!IsHoldingItem)
            highlightPresenter.UpdateIdleHover(view, eventData);
    }

    private void HandleGridPointerExit(InventoryGridView view)
    {
        if (!IsHoldingItem)
            highlightPresenter.HandleViewExited(view);
    }

    private void HandleGridPointerMove(InventoryGridView view, PointerEventData eventData)
    {
        if (!IsHoldingItem)
            highlightPresenter.UpdateIdleHover(view, eventData);
    }

    private void HandleGridPointerDown(InventoryGridView view, PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (view == null || view.Grid == null) return;

        if (!view.TryScreenPointToCell(eventData.position, eventData.pressEventCamera, out var cell))
            return;

        if (!IsHoldingItem)
        {
            if (IsQuickTransferHeld() && TryQuickTransfer(view, cell, eventData.position, eventData.pressEventCamera))
                return;

            TryPickUpItem(view, cell, eventData.position, eventData.pressEventCamera);
            return;
        }

        pickedUpOnCurrentPress = false;
        TryDropAt(view, cell, eventData.position, eventData.pressEventCamera);
    }

    private void HandleGridPointerUp(InventoryGridView view, PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (!IsHoldingItem || !pickedUpOnCurrentPress) return;

        pickedUpOnCurrentPress = false;

        var dragDistSqr = (eventData.position - pickupScreenPos).sqrMagnitude;
        if (!hasDraggedPastThreshold && dragDistSqr < dragThresholdPixels * dragThresholdPixels)
            return;

        var eventCam = eventData.pressEventCamera != null ? eventData.pressEventCamera : GetEventCamera();
        if (TryFindGridUnderScreenPoint(eventData.position, eventCam, out var targetView, out var targetCell))
        {
            if (TryDropAt(targetView, targetCell, eventData.position, eventCam))
                return;
        }
        else
        {
            var externalResult = TryDropOnExternalTargets(eventData.position, eventCam);
            if (externalResult == InventoryDropResult.HandledConsumeItem)
            {
                swapHistory.Clear();
                ClearHeldState();
                return;
            }

            if (externalResult == InventoryDropResult.NotHandled
                && AllowDiscardOutside
                && swapHistory.Count == 0
                && !IsPointerOverAnyRegisteredViewPanel(eventData.position, eventCam))
            {
                var discarded = heldItem;
                ClearHeldState();
                if (discarded != null && discarded.ItemData != null)
                {
                    Debug.Log($"[Инвентарь] Выброшен предмет: {discarded.ItemData.DisplayName} x{discarded.StackCount}", this);
                    OnItemDiscarded?.Invoke(discarded.ItemData, discarded.StackCount);
                }

                return;
            }
        }

        CancelActiveDrag();
    }

    private bool IsQuickTransferHeld() =>
        quickTransferModifierAction != null
        && quickTransferModifierAction.action != null
        && quickTransferModifierAction.action.IsPressed();

    private bool TryQuickTransfer(
        InventoryGridView view,
        Vector2Int cell,
        Vector2 screenPos,
        Camera eventCamera)
    {
        var grid = view.Grid;
        if (grid == null || !grid.IsCellActive(cell.x, cell.y)) return false;

        var item = grid.GetItemAt(cell.x, cell.y);
        if (item == null || item.ItemData == null) return false;

        viewOwners.TryGetValue(view, out var sourceContainer);

        for (var i = quickActionHandlers.Count - 1; i >= 0; i--)
        {
            if (quickActionHandlers[i].TryHandleQuickAction(sourceContainer, grid, item))
            {
                highlightPresenter.UpdateIdleHover(view, screenPos, eventCamera);
                return true;
            }
        }

        if (sourceContainer == null) return false;

        var targetContainer = FindOtherActiveContainer(sourceContainer);
        if (targetContainer == null) return false;

        var savedOrigin = item.Origin;
        var savedRot = item.RotationSteps;
        if (!grid.Remove(item)) return false;

        targetContainer.TryAutoAdd(item.ItemData, item.StackCount, out var remaining);
        if (remaining > 0)
        {
            item.SetStackCount(remaining);
            RestoreSingleItem(item, sourceContainer, grid, savedOrigin, savedRot);
        }

        highlightPresenter.UpdateIdleHover(view, screenPos, eventCamera);
        return true;
    }

    private InventoryContainer FindOtherActiveContainer(InventoryContainer exclude)
    {
        for (var i = 0; i < registeredViews.Count; i++)
        {
            var view = registeredViews[i];
            if (view == null || !view.isActiveAndEnabled) continue;
            if (!viewOwners.TryGetValue(view, out var owner)) continue;

            if (owner != null && owner != exclude)
                return owner;
        }

        return null;
    }

    private bool IsPointerOverAnyRegisteredViewPanel(Vector2 screenPos, Camera eventCamera)
    {
        for (var i = 0; i < registeredViews.Count; i++)
        {
            var view = registeredViews[i];
            if (view == null || !view.isActiveAndEnabled) continue;

            if (view.transform is RectTransform rt
                && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, eventCamera))
            {
                return true;
            }
        }

        return false;
    }

    private void TryPickUpItem(
        InventoryGridView view,
        Vector2Int cell,
        Vector2 screenPos,
        Camera eventCamera)
    {
        var grid = view.Grid;
        if (grid == null || !grid.IsCellActive(cell.x, cell.y)) return;

        var item = grid.GetItemAt(cell.x, cell.y);
        if (item == null || item.ItemData == null) return;

        var localGrab = cell - item.Origin;
        var savedOrigin = item.Origin;
        var savedRot = item.RotationSteps;

        if (!grid.Remove(item)) return;

        swapHistory.Clear();
        heldItem = item;
        viewOwners.TryGetValue(view, out originContainer);
        originGrid = grid;
        originPos = savedOrigin;
        originRotation = savedRot;
        heldRotation = savedRot;
        grabOffset = localGrab;

        pickedUpOnCurrentPress = true;
        hasDraggedPastThreshold = false;
        pickupScreenPos = screenPos;

        RefreshGhostVisual(view.CellSize, view.CellSpacing, screenPos, eventCamera);
        UpdateHeldPreview(screenPos, eventCamera, forceRefresh: true);
    }

    private bool TryDropAt(
        InventoryGridView targetView,
        Vector2Int hoveredCell,
        Vector2 screenPos,
        Camera eventCamera)
    {
        if (!IsHoldingItem || targetView == null || targetView.Grid == null)
            return false;

        var targetGrid = targetView.Grid;
        var placementOrigin = hoveredCell - grabOffset;
        var check = targetGrid.CheckPlacement(
            heldItem.ItemData,
            placementOrigin,
            heldRotation,
            incomingStackCount: heldItem.StackCount);

        if (check.Status == InventoryPlacementStatus.Valid)
        {
            var maxAllowed = targetGrid.GetEffectiveMaxStack(heldItem.ItemData);

            if (heldItem.StackCount <= maxAllowed)
            {
                if (!targetGrid.TryPlace(heldItem, placementOrigin, heldRotation))
                    return false;

                swapHistory.Clear();
                ClearHeldState();
                highlightPresenter.UpdateIdleHover(targetView, screenPos, eventCamera);
                return true;
            }

            var placedPart = new InventoryItemInstance(heldItem.ItemData, maxAllowed);
            if (!targetGrid.TryPlace(placedPart, placementOrigin, heldRotation))
                return false;

            heldItem.SetStackCount(heldItem.StackCount - maxAllowed);
            swapHistory.Clear();

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPreview(screenPos, eventCamera, forceRefresh: true);
            return true;
        }

        if (check.Status == InventoryPlacementStatus.CanStack && check.BlockingItem != null)
        {
            if (!targetGrid.TryStackInto(heldItem, check.BlockingItem, out _))
                return false;

            swapHistory.Clear();

            if (heldItem.StackCount <= 0)
            {
                ClearHeldState();
                highlightPresenter.UpdateIdleHover(targetView, screenPos, eventCamera);
                return true;
            }

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPreview(screenPos, eventCamera, forceRefresh: true);
            return true;
        }

        if (check.Status == InventoryPlacementStatus.CanSwap && check.BlockingItem != null)
        {
            var blocker = check.BlockingItem;
            var blockerOrigin = blocker.Origin;
            var blockerRot = blocker.RotationSteps;
            var placedItem = heldItem;

            if (!targetGrid.TrySwap(placedItem, placementOrigin, heldRotation, out var swappedOut)
                || swappedOut == null)
            {
                return false;
            }

            viewOwners.TryGetValue(targetView, out var targetContainer);

            swapHistory.Push(new SwapRecord(
                placedItem,
                targetContainer,
                targetGrid,
                blockerOrigin,
                blockerRot,
                originContainer,
                originGrid,
                originPos,
                originRotation));

            heldItem = swappedOut;
            originContainer = targetContainer;
            originGrid = targetGrid;
            originPos = blockerOrigin;
            originRotation = blockerRot;
            heldRotation = blockerRot;
            grabOffset = ResolveGrabOffsetForSwappedItem(swappedOut, hoveredCell, blockerOrigin);

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPreview(screenPos, eventCamera, forceRefresh: true);
            return true;
        }

        return false;
    }

    private Vector2Int ResolveGrabOffsetForSwappedItem(
        InventoryItemInstance swappedOut,
        Vector2Int hoveredCell,
        Vector2Int swappedOrigin)
    {
        InventoryShapeUtility.GetNormalizedCells(swappedOut.ItemData, swappedOut.RotationSteps, shapeBuffer);
        var desiredLocal = hoveredCell - swappedOrigin;

        for (var i = 0; i < shapeBuffer.Count; i++)
        {
            if (shapeBuffer[i] == desiredLocal)
                return desiredLocal;
        }

        return shapeBuffer.Count > 0 ? shapeBuffer[0] : Vector2Int.zero;
    }

    private void RotateHeldItem(int stepDelta)
    {
        if (!IsHoldingItem || heldItem.ItemData == null || !heldItem.ItemData.CanRotate)
            return;

        var nextRotation = InventoryShapeUtility.NormalizeRotation(heldRotation + stepDelta);
        if (nextRotation == heldRotation) return;

        grabOffset = InventoryShapeUtility.RotateLocalAnchor(
            heldItem.ItemData,
            grabOffset,
            heldRotation,
            nextRotation);

        heldRotation = nextRotation;

        var screenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : pickupScreenPos;
        var eventCam = GetEventCamera();

        var lastPreview = highlightPresenter.LastPreviewView;
        var cellSize = lastPreview != null ? lastPreview.CellSize : 48f;
        var cellSpacing = lastPreview != null ? lastPreview.CellSpacing : 3f;

        RefreshGhostVisual(cellSize, cellSpacing, screenPos, eventCam);
        UpdateHeldPreview(screenPos, eventCam, forceRefresh: true);
    }

    private void RefreshGhostVisual(float cellSize, float cellSpacing, Vector2 screenPos, Camera eventCamera)
    {
        if (dragGhost == null || heldItem == null) return;

        dragGhost.Show(
            heldItem.ItemData,
            heldRotation,
            heldItem.StackCount,
            grabOffset,
            cellSize,
            cellSpacing);
        dragGhost.UpdatePosition(dragLayer, screenPos, eventCamera);
    }

    private void UpdateHeldPreview(Vector2 screenPos, Camera eventCamera, bool forceRefresh)
    {
        if (!TryFindGridUnderScreenPoint(screenPos, eventCamera, out var targetView, out var hoveredCell))
        {
            highlightPresenter.ResetPreview();
            return;
        }

        highlightPresenter.UpdateHeldPreview(
            targetView,
            hoveredCell,
            heldItem,
            heldRotation,
            grabOffset,
            forceRefresh);
    }

    private bool TryFindGridUnderScreenPoint(
        Vector2 screenPos,
        Camera eventCamera,
        out InventoryGridView foundView,
        out Vector2Int foundCell)
    {
        for (var i = registeredViews.Count - 1; i >= 0; i--)
        {
            var view = registeredViews[i];
            if (view == null || !view.isActiveAndEnabled || view.Grid == null)
                continue;

            if (view.TryScreenPointToCell(screenPos, eventCamera, out foundCell))
            {
                foundView = view;
                return true;
            }
        }

        foundView = null;
        foundCell = Vector2Int.zero;
        return false;
    }

    private void RestoreSingleItem(
        InventoryItemInstance item,
        InventoryContainer preferredContainer,
        InventoryGrid preferredGrid,
        Vector2Int preferredOrigin,
        int preferredRotation)
    {
        if (item == null || item.ItemData == null || item.StackCount <= 0) return;

        if (preferredGrid != null && preferredGrid.IsUnlocked)
        {
            if (item.StackCount <= preferredGrid.GetEffectiveMaxStack(item.ItemData)
                && preferredGrid.TryPlace(item, preferredOrigin, preferredRotation))
            {
                return;
            }

            var existingAtSpot = preferredGrid.GetItemAt(preferredOrigin.x, preferredOrigin.y);
            if (existingAtSpot != null && preferredGrid.TryStackInto(item, existingAtSpot, out _) && item.StackCount <= 0)
                return;

            if (preferredGrid.TryStackIntoExisting(item))
                return;

            if (preferredGrid.TryPlaceOrSplitInstance(item))
                return;
        }

        if (preferredContainer != null && preferredContainer.TryRestoreInstance(item, skipGrid: preferredGrid))
            return;

        foreach (var pair in viewOwners)
        {
            var container = pair.Value;
            if (container == null || container == preferredContainer) continue;

            if (container.TryRestoreInstance(item))
                return;
        }

        for (var i = 0; i < registeredViews.Count; i++)
        {
            var grid = registeredViews[i] != null ? registeredViews[i].Grid : null;
            if (grid == null || grid == preferredGrid || !grid.IsUnlocked) continue;

            if (grid.TryStackIntoExisting(item) || grid.TryPlaceOrSplitInstance(item))
                return;
        }

        if (item.StackCount > 0)
        {
            Debug.LogError(
                $"[InventoryDragController] Не удалось вернуть предмет '{item.ItemData.DisplayName}' x{item.StackCount} ни в один контейнер.",
                this);
            OnItemOverflowed?.Invoke(item.ItemData, item.StackCount);
        }
    }

    private void ClearHeldState()
    {
        heldItem = null;
        originContainer = null;
        originGrid = null;
        pickedUpOnCurrentPress = false;
        hasDraggedPastThreshold = false;

        if (dragGhost != null)
            dragGhost.Hide();

        highlightPresenter.ResetPreview();
    }

    private Camera GetEventCamera()
    {
        if (rootCanvas == null && dragLayer != null)
            rootCanvas = dragLayer.GetComponentInParent<Canvas>();

        if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return rootCanvas.worldCamera;
    }

    private InventoryDropResult TryDropOnExternalTargets(Vector2 screenPos, Camera eventCamera)
    {
        for (var i = externalDropTargets.Count - 1; i >= 0; i--)
        {
            var result = externalDropTargets[i].TryHandleDrop(heldItem, screenPos, eventCamera);
            if (result != InventoryDropResult.NotHandled)
                return result;
        }

        return InventoryDropResult.NotHandled;
    }
}