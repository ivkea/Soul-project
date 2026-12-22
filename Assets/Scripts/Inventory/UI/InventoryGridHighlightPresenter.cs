using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InventoryGridHighlightPresenter
{
    private readonly List<Vector2Int> shapeBuffer = new(16);

    private InventoryGridView highlightedView;
    private InventoryGridView lastPreviewView;
    private Vector2Int lastPreviewCell;
    private int lastPreviewRotation = -1;
    private bool hasLastPreview;

    public InventoryGridView LastPreviewView => lastPreviewView;

    public void UpdateHeldPreview(
        InventoryGridView targetView,
        Vector2Int hoveredCell,
        InventoryItemInstance heldItem,
        int heldRotation,
        Vector2Int grabOffset,
        bool forceRefresh)
    {
        if (targetView == null || targetView.Grid == null || heldItem == null || heldItem.ItemData == null)
        {
            ResetPreview();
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

        ClearHighlightsOnly();

        lastPreviewView = targetView;
        lastPreviewCell = hoveredCell;
        lastPreviewRotation = heldRotation;
        hasLastPreview = true;
        highlightedView = targetView;

        var placementOrigin = hoveredCell - grabOffset;
        var check = targetView.Grid.CheckPlacement(
            heldItem.ItemData,
            placementOrigin,
            heldRotation,
            incomingStackCount: heldItem.StackCount);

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

    public void UpdateIdleHover(InventoryGridView view, PointerEventData eventData) =>
        UpdateIdleHover(view, eventData.position, eventData.pressEventCamera);

    public void UpdateIdleHover(InventoryGridView view, Vector2 screenPos, Camera eventCamera)
    {
        if (view == null || view.Grid == null) return;

        ClearHighlightsOnly();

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

    public void HandleViewExited(InventoryGridView view)
    {
        if (highlightedView == view)
            ClearHighlightsOnly();
    }

    public void HandleViewUnregistered(InventoryGridView view)
    {
        if (highlightedView == view)
        {
            view.ClearAllHighlights();
            highlightedView = null;
        }

        if (lastPreviewView == view)
        {
            lastPreviewView = null;
            hasLastPreview = false;
        }
    }

    public void ResetPreview()
    {
        if (hasLastPreview || highlightedView != null)
        {
            ClearHighlightsOnly();
            hasLastPreview = false;
            lastPreviewView = null;
            lastPreviewRotation = -1;
        }
    }

    private void ClearHighlightsOnly()
    {
        if (highlightedView != null)
        {
            highlightedView.ClearAllHighlights();
            highlightedView = null;
        }
    }
}