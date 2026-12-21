using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class InventoryDragController : MonoBehaviour, ICancelHandler
{
    private readonly struct SwapRecord
    {
        public InventoryItemInstance PlacedItem { get; }
        public InventoryGrid PlacedGrid { get; }
        public Vector2Int DisplacedOrigin { get; }
        public int DisplacedRotation { get; }
        public InventoryGrid PreviousOriginGrid { get; }
        public Vector2Int PreviousOriginPos { get; }
        public int PreviousOriginRotation { get; }

        public SwapRecord(
            InventoryItemInstance placedItem,
            InventoryGrid placedGrid,
            Vector2Int displacedOrigin,
            int displacedRotation,
            InventoryGrid previousOriginGrid,
            Vector2Int previousOriginPos,
            int previousOriginRotation)
        {
            PlacedItem = placedItem;
            PlacedGrid = placedGrid;
            DisplacedOrigin = displacedOrigin;
            DisplacedRotation = displacedRotation;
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
    [SerializeField] private bool rotateWithRightClick = true;

    [Header("Параметры перетаскивания")]
    [Min(2f)]
    [SerializeField] private float dragThresholdPixels = 10f;

    private readonly List<InventoryGridView> registeredViews = new();
    private readonly List<IInventoryDropTarget> externalDropTargets = new();
    private readonly Stack<SwapRecord> swapHistory = new();
    private readonly List<Vector2Int> shapeBuffer = new(16);

    private Canvas rootCanvas;

    private InventoryItemInstance heldItem;
    private InventoryGrid originGrid;
    private Vector2Int originPos;
    private int originRotation;
    private int heldRotation;
    private Vector2Int grabOffset;

    private bool pickedUpOnCurrentPress;
    private bool hasDraggedPastThreshold;
    private Vector2 pickupScreenPos;

    private InventoryGridView highlightedView;
    private InventoryGridView lastPreviewView;
    private Vector2Int lastPreviewCell;
    private int lastPreviewRotation = -1;
    private bool hasLastPreview;

    public bool IsHoldingItem => heldItem != null;
    public InventoryItemInstance HeldItem => heldItem;

    private void Awake()
    {
        if (dragLayer != null)
            rootCanvas = dragLayer.GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        if (windowManager != null)
            windowManager.RegisterCancelHandler(this);

        SubscribeRotationInput();
    }

    private void OnDisable()
    {
        CancelActiveDrag();
        ClearHighlights();
        UnsubscribeRotationInput();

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

        if (rotateWithRightClick && Mouse.current.rightButton.wasPressedThisFrame)
            RotateHeldItem(1);

        if ((rotateClockwiseAction == null || rotateClockwiseAction.action == null)
            && Keyboard.current != null
            && Keyboard.current.rKey.wasPressedThisFrame)
        {
            RotateHeldItem(1);
        }

        var eventCam = GetEventCamera();
        if (dragGhost != null)
            dragGhost.UpdatePosition(dragLayer, mousePos, eventCam);

        UpdateHeldPlacementHighlight(mousePos, eventCam, forceRefresh: false);
    }

    public void RegisterGridView(InventoryGridView view)
    {
        if (view == null || registeredViews.Contains(view)) return;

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

        if (highlightedView == view)
        {
            view.ClearAllHighlights();
            highlightedView = null;
        }

        if (IsHoldingItem && (view.Grid == originGrid || registeredViews.Count == 0))
            CancelActiveDrag();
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
        var targetGrid = originGrid;
        var targetPos = originPos;
        var targetRot = originRotation;

        ClearHeldState();

        if (swapHistory.Count == 0)
        {
            RestoreSingleItem(itemToRestore, targetGrid, targetPos, targetRot);
            return;
        }

        while (swapHistory.Count > 0)
        {
            var record = swapHistory.Pop();
            record.PlacedGrid?.Remove(record.PlacedItem);
            RestoreSingleItem(itemToRestore, record.PlacedGrid, record.DisplacedOrigin, record.DisplacedRotation);

            itemToRestore = record.PlacedItem;
            targetGrid = record.PreviousOriginGrid;
            targetPos = record.PreviousOriginPos;
            targetRot = record.PreviousOriginRotation;
        }

        RestoreSingleItem(itemToRestore, targetGrid, targetPos, targetRot);
    }

    private void HandleGridPointerEnter(InventoryGridView view, PointerEventData eventData)
    {
        if (!IsHoldingItem)
            UpdateIdleHoverHighlight(view, eventData);
    }

    private void HandleGridPointerExit(InventoryGridView view)
    {
        if (!IsHoldingItem && highlightedView == view)
            ClearHighlights();
    }

    private void HandleGridPointerMove(InventoryGridView view, PointerEventData eventData)
    {
        if (!IsHoldingItem)
            UpdateIdleHoverHighlight(view, eventData);
    }

    private void HandleGridPointerDown(InventoryGridView view, PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (view == null || view.Grid == null) return;

        if (!view.TryScreenPointToCell(eventData.position, eventData.pressEventCamera, out var cell))
            return;

        if (!IsHoldingItem)
        {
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
            TryDropOnExternalTargets(eventData.position, eventCam);
        }

        CancelActiveDrag();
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
        originGrid = grid;
        originPos = savedOrigin;
        originRotation = savedRot;
        heldRotation = savedRot;
        grabOffset = localGrab;

        pickedUpOnCurrentPress = true;
        hasDraggedPastThreshold = false;
        pickupScreenPos = screenPos;

        RefreshGhostVisual(view.CellSize, view.CellSpacing, screenPos, eventCamera);
        UpdateHeldPlacementHighlight(screenPos, eventCamera, forceRefresh: true);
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
        var check = EvaluateDropCheck(targetGrid, placementOrigin);

        if (check.Status == InventoryPlacementStatus.Valid)
        {
            var maxAllowed = targetGrid.GetEffectiveMaxStack(heldItem.ItemData);

            if (heldItem.StackCount <= maxAllowed)
            {
                if (!targetGrid.TryPlace(heldItem, placementOrigin, heldRotation))
                    return false;

                swapHistory.Clear();
                ClearHeldState();
                UpdateIdleHoverHighlight(targetView, screenPos, eventCamera);
                return true;
            }

            var placedPart = new InventoryItemInstance(heldItem.ItemData, maxAllowed);
            if (!targetGrid.TryPlace(placedPart, placementOrigin, heldRotation))
                return false;

            heldItem.SetStackCount(heldItem.StackCount - maxAllowed);
            swapHistory.Clear();

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPlacementHighlight(screenPos, eventCamera, forceRefresh: true);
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
                UpdateIdleHoverHighlight(targetView, screenPos, eventCamera);
                return true;
            }

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPlacementHighlight(screenPos, eventCamera, forceRefresh: true);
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

            swapHistory.Push(new SwapRecord(
                placedItem,
                targetGrid,
                blockerOrigin,
                blockerRot,
                originGrid,
                originPos,
                originRotation));

            heldItem = swappedOut;
            originGrid = targetGrid;
            originPos = blockerOrigin;
            originRotation = blockerRot;
            heldRotation = blockerRot;
            grabOffset = ResolveGrabOffsetForSwappedItem(swappedOut, hoveredCell, blockerOrigin);

            RefreshGhostVisual(targetView.CellSize, targetView.CellSpacing, screenPos, eventCamera);
            UpdateHeldPlacementHighlight(screenPos, eventCamera, forceRefresh: true);
            return true;
        }

        return false;
    }

    private InventoryPlacementCheck EvaluateDropCheck(InventoryGrid targetGrid, Vector2Int placementOrigin)
    {
        var check = targetGrid.CheckPlacement(heldItem.ItemData, placementOrigin, heldRotation);

        if (check.Status == InventoryPlacementStatus.CanSwap
            && heldItem.StackCount > targetGrid.GetEffectiveMaxStack(heldItem.ItemData))
        {
            return new InventoryPlacementCheck(InventoryPlacementStatus.Blocked);
        }

        return check;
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

        var cellSize = lastPreviewView != null ? lastPreviewView.CellSize : 48f;
        var cellSpacing = lastPreviewView != null ? lastPreviewView.CellSpacing : 3f;

        RefreshGhostVisual(cellSize, cellSpacing, screenPos, eventCam);
        UpdateHeldPlacementHighlight(screenPos, eventCam, forceRefresh: true);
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

    private void UpdateHeldPlacementHighlight(Vector2 screenPos, Camera eventCamera, bool forceRefresh)
    {
        var found = TryFindGridUnderScreenPoint(screenPos, eventCamera, out var targetView, out var hoveredCell);

        if (!found)
        {
            if (hasLastPreview || highlightedView != null)
            {
                ClearHighlights();
                hasLastPreview = false;
                lastPreviewView = null;
            }
            return;
        }

        if (!forceRefresh
            && hasLastPreview
            && lastPreviewView == targetView
            && lastPreviewCell == hoveredCell
            && lastPreviewRotation == heldRotation)
        {
            return;
        }

        ClearHighlights();

        lastPreviewView = targetView;
        lastPreviewCell = hoveredCell;
        lastPreviewRotation = heldRotation;
        hasLastPreview = true;
        highlightedView = targetView;

        var placementOrigin = hoveredCell - grabOffset;
        var check = EvaluateDropCheck(targetView.Grid, placementOrigin);
        var cellState = check.Status switch
        {
            InventoryPlacementStatus.Valid => InventoryCellState.Valid,
            InventoryPlacementStatus.CanStack => InventoryCellState.CanStack,
            InventoryPlacementStatus.CanSwap => InventoryCellState.CanSwap,
            _ => InventoryCellState.Invalid
        };

        InventoryShapeUtility.GetNormalizedCells(heldItem.ItemData, heldRotation, shapeBuffer);
        for (var i = 0; i < shapeBuffer.Count; i++)
        {
            var coord = placementOrigin + shapeBuffer[i];
            if (targetView.Grid.IsCellActive(coord.x, coord.y))
                targetView.SetCellState(coord, cellState);
        }
    }

    private void UpdateIdleHoverHighlight(InventoryGridView view, PointerEventData eventData) =>
        UpdateIdleHoverHighlight(view, eventData.position, eventData.pressEventCamera);

    private void UpdateIdleHoverHighlight(InventoryGridView view, Vector2 screenPos, Camera eventCamera)
    {
        if (view == null || view.Grid == null) return;

        ClearHighlights();

        if (!view.TryScreenPointToCell(screenPos, eventCamera, out var cell))
            return;

        if (!view.Grid.IsCellActive(cell.x, cell.y))
            return;

        highlightedView = view;

        var item = view.Grid.GetItemAt(cell.x, cell.y);
        if (item == null || item.ItemData == null)
        {
            view.SetCellState(cell, InventoryCellState.Hover);
            return;
        }

        InventoryShapeUtility.GetNormalizedCells(item.ItemData, item.RotationSteps, shapeBuffer);
        for (var i = 0; i < shapeBuffer.Count; i++)
            view.SetCellState(item.Origin + shapeBuffer[i], InventoryCellState.Hover);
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
        InventoryGrid preferredGrid,
        Vector2Int preferredOrigin,
        int preferredRotation)
    {
        if (item == null || item.ItemData == null) return;

        if (preferredGrid != null && preferredGrid.IsUnlocked)
        {
            if (preferredGrid.TryPlace(item, preferredOrigin, preferredRotation))
                return;

            var existingAtSpot = preferredGrid.GetItemAt(preferredOrigin.x, preferredOrigin.y);
            if (existingAtSpot != null && preferredGrid.TryStackInto(item, existingAtSpot, out _) && item.StackCount <= 0)
                return;

            if (preferredGrid.TryFindFreeSpot(item.ItemData, allowRotation: true, out var freeOrigin, out var freeRot)
                && preferredGrid.TryPlace(item, freeOrigin, freeRot))
            {
                return;
            }
        }

        for (var i = 0; i < registeredViews.Count; i++)
        {
            var grid = registeredViews[i]?.Grid;
            if (grid == null || !grid.IsUnlocked) continue;

            if (grid.TryFindFreeSpot(item.ItemData, allowRotation: true, out var freeOrigin, out var freeRot)
                && grid.TryPlace(item, freeOrigin, freeRot))
            {
                return;
            }
        }
    }

    private void ClearHeldState()
    {
        heldItem = null;
        originGrid = null;
        pickedUpOnCurrentPress = false;
        hasDraggedPastThreshold = false;
        hasLastPreview = false;
        lastPreviewView = null;

        if (dragGhost != null)
            dragGhost.Hide();

        ClearHighlights();
    }

    private void ClearHighlights()
    {
        if (highlightedView != null)
        {
            highlightedView.ClearAllHighlights();
            highlightedView = null;
        }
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

    private void HandleRotateClockwise(InputAction.CallbackContext _) => RotateHeldItem(1);

    private void HandleRotateCounterClockwise(InputAction.CallbackContext _) => RotateHeldItem(-1);

    private Camera GetEventCamera()
    {
        if (rootCanvas == null && dragLayer != null)
            rootCanvas = dragLayer.GetComponentInParent<Canvas>();

        if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return rootCanvas.worldCamera;
    }

    private bool TryDropOnExternalTargets(Vector2 screenPos, Camera eventCamera)
    {
        for (var i = externalDropTargets.Count - 1; i >= 0; i--)
        {
            if (externalDropTargets[i].TryHandleDrop(heldItem, screenPos, eventCamera))
                return true;
        }

        return false;
    }
}