using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryGrid
{
    private readonly List<InventoryItemInstance> items = new();
    private readonly List<Vector2Int> checkShapeBuffer = new(16);
    private readonly List<Vector2Int> workShapeBuffer = new(16);

    private InventoryGridLayout layout;
    private bool[,] activeMask;
    private InventoryItemInstance[,] cells;

    public InventoryGridLayout Layout => layout;
    public string CompartmentId => layout != null ? layout.CompartmentId : string.Empty;
    public string DisplayName => layout != null ? layout.DisplayName : string.Empty;
    public bool IsUnlocked => layout != null && layout.IsUnlocked;
    public bool IsProtectedOnDeath => layout != null && layout.IsProtectedOnDeath;
    public int AutoPickupPriority => layout != null ? layout.AutoPickupPriority : 0;
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int ActiveCellCount { get; private set; }
    public int LayoutVersion { get; private set; }
    public IReadOnlyList<InventoryItemInstance> Items => items;

    public event Action<InventoryGrid> OnGridChanged;
    public event Action<InventoryGrid> OnLayoutChanged;

    public InventoryGrid(InventoryGridLayout initialLayout)
    {
        ApplyLayout(initialLayout);
    }

    public void ApplyLayout(InventoryGridLayout newLayout, List<InventoryItemInstance> displacedItems = null)
    {
        if (newLayout == null) return;

        var previousItems = new List<InventoryItemInstance>(items);

        layout = newLayout;
        Width = layout.Width;
        Height = layout.Height;
        activeMask = new bool[Width, Height];
        cells = new InventoryItemInstance[Width, Height];
        items.Clear();

        var activeCount = 0;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var isActive = layout.IsCellActive(x, y);
                activeMask[x, y] = isActive;
                if (isActive) activeCount++;
            }
        }

        ActiveCellCount = activeCount;
        LayoutVersion++;

        for (var i = 0; i < previousItems.Count; i++)
        {
            var item = previousItems[i];
            if (item == null || item.ItemData == null) continue;

            if (TryPlaceInternal(item, item.Origin, item.RotationSteps))
                continue;

            if (TryFindFreeSpot(item.ItemData, item.ItemData.CanRotate, out var fallbackOrigin, out var fallbackRot)
                && TryPlaceInternal(item, fallbackOrigin, fallbackRot))
            {
                continue;
            }

            displacedItems?.Add(item);
        }

        OnLayoutChanged?.Invoke(this);
        OnGridChanged?.Invoke(this);
    }

    public bool IsCellActive(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return false;

        return activeMask[x, y];
    }

    public InventoryItemInstance GetItemAt(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return null;

        return cells[x, y];
    }

    public int GetEffectiveMaxStack(ItemSO itemData)
    {
        if (itemData == null) return 1;

        if (layout != null && layout.MaxStackOverride > 0)
            return layout.MaxStackOverride;

        return itemData.MaxStack;
    }

    public InventoryPlacementCheck CheckPlacement(
        ItemSO itemData,
        Vector2Int origin,
        int rotationSteps,
        InventoryItemInstance ignoredItem = null,
        int incomingStackCount = 1)
    {
        if (!IsUnlocked || itemData == null)
            return new InventoryPlacementCheck(InventoryPlacementStatus.OutOfBounds);

        if (!layout.IsCategoryAllowed(itemData.Category))
            return new InventoryPlacementCheck(InventoryPlacementStatus.CategoryNotAllowed);

        InventoryShapeUtility.GetNormalizedCells(itemData, rotationSteps, checkShapeBuffer);

        InventoryItemInstance singleBlocker = null;

        for (var i = 0; i < checkShapeBuffer.Count; i++)
        {
            var cell = origin + checkShapeBuffer[i];
            if (!IsCellActive(cell.x, cell.y))
                return new InventoryPlacementCheck(InventoryPlacementStatus.OutOfBounds);

            var occupant = cells[cell.x, cell.y];
            if (occupant == null || occupant == ignoredItem)
                continue;

            if (singleBlocker == null)
            {
                singleBlocker = occupant;
            }
            else if (singleBlocker != occupant)
            {
                return new InventoryPlacementCheck(InventoryPlacementStatus.Blocked);
            }
        }

        if (singleBlocker == null)
            return new InventoryPlacementCheck(InventoryPlacementStatus.Valid);

        var maxAllowed = GetEffectiveMaxStack(itemData);

        if (singleBlocker.ItemData == itemData && singleBlocker.StackCount < maxAllowed)
            return new InventoryPlacementCheck(InventoryPlacementStatus.CanStack, singleBlocker);

        if (incomingStackCount > maxAllowed)
            return new InventoryPlacementCheck(InventoryPlacementStatus.Blocked);

        return new InventoryPlacementCheck(InventoryPlacementStatus.CanSwap, singleBlocker);
    }

    public bool TryPlace(InventoryItemInstance item, Vector2Int origin, int rotationSteps)
    {
        if (item == null || item.ItemData == null) return false;

        var check = CheckPlacement(item.ItemData, origin, rotationSteps, ignoredItem: item, incomingStackCount: item.StackCount);
        if (check.Status != InventoryPlacementStatus.Valid)
            return false;

        if (items.Contains(item))
            ClearItemCells(item);
        else
            items.Add(item);

        WriteItemCells(item, origin, rotationSteps);
        OnGridChanged?.Invoke(this);
        return true;
    }

    public bool TryStackInto(InventoryItemInstance incoming, InventoryItemInstance target, out int addedAmount)
    {
        addedAmount = 0;
        if (incoming == null || target == null || incoming == target) return false;
        if (!items.Contains(target)) return false;
        if (incoming.ItemData == null || incoming.ItemData != target.ItemData) return false;

        var maxStack = GetEffectiveMaxStack(target.ItemData);
        var freeSpace = maxStack - target.StackCount;
        if (freeSpace <= 0) return false;

        addedAmount = Mathf.Min(freeSpace, incoming.StackCount);
        target.SetStackCount(target.StackCount + addedAmount);
        incoming.SetStackCount(incoming.StackCount - addedAmount);

        OnGridChanged?.Invoke(this);
        return addedAmount > 0;
    }

    public bool TryStackIntoExisting(InventoryItemInstance incoming)
    {
        if (!IsUnlocked || incoming == null || incoming.ItemData == null || incoming.StackCount <= 0)
            return false;

        if (!layout.IsCategoryAllowed(incoming.ItemData.Category))
            return false;

        var maxStack = GetEffectiveMaxStack(incoming.ItemData);
        if (maxStack <= 1) return false;

        var changed = false;

        for (var i = 0; i < items.Count && incoming.StackCount > 0; i++)
        {
            var existing = items[i];
            if (existing == incoming || existing.ItemData != incoming.ItemData || existing.StackCount >= maxStack)
                continue;

            var toAdd = Mathf.Min(incoming.StackCount, maxStack - existing.StackCount);
            existing.SetStackCount(existing.StackCount + toAdd);
            incoming.SetStackCount(incoming.StackCount - toAdd);
            changed = true;
        }

        if (changed)
            OnGridChanged?.Invoke(this);

        return incoming.StackCount <= 0;
    }

    public bool TryPlaceOrSplitInstance(InventoryItemInstance item)
    {
        if (!IsUnlocked || item == null || item.ItemData == null || item.StackCount <= 0)
            return false;

        if (!layout.IsCategoryAllowed(item.ItemData.Category))
            return false;

        var maxAllowed = GetEffectiveMaxStack(item.ItemData);

        while (item.StackCount > maxAllowed)
        {
            if (!TryFindFreeSpot(item.ItemData, allowRotation: true, out var splitOrigin, out var splitRot))
                return false;

            var part = new InventoryItemInstance(item.ItemData, maxAllowed);
            if (!TryPlace(part, splitOrigin, splitRot))
                return false;

            item.SetStackCount(item.StackCount - maxAllowed);
        }

        if (TryFindFreeSpot(item.ItemData, allowRotation: true, out var freeOrigin, out var freeRot)
            && TryPlace(item, freeOrigin, freeRot))
        {
            return true;
        }

        return false;
    }

    public bool TrySwap(
        InventoryItemInstance incoming,
        Vector2Int origin,
        int rotationSteps,
        out InventoryItemInstance swappedOut)
    {
        swappedOut = null;
        if (incoming == null || incoming.ItemData == null) return false;

        var check = CheckPlacement(
            incoming.ItemData,
            origin,
            rotationSteps,
            ignoredItem: incoming,
            incomingStackCount: incoming.StackCount);

        if (check.Status != InventoryPlacementStatus.CanSwap || check.BlockingItem == null)
            return false;

        swappedOut = check.BlockingItem;
        ClearItemCells(swappedOut);
        items.Remove(swappedOut);

        if (items.Contains(incoming))
            ClearItemCells(incoming);
        else
            items.Add(incoming);

        WriteItemCells(incoming, origin, rotationSteps);
        OnGridChanged?.Invoke(this);
        return true;
    }

    public bool Remove(InventoryItemInstance item)
    {
        if (item == null || !items.Remove(item))
            return false;

        ClearItemCells(item);
        OnGridChanged?.Invoke(this);
        return true;
    }

    public void Clear()
    {
        if (items.Count == 0) return;

        items.Clear();
        Array.Clear(cells, 0, cells.Length);
        OnGridChanged?.Invoke(this);
    }

    public bool TryFindFreeSpot(
        ItemSO itemData,
        bool allowRotation,
        out Vector2Int foundOrigin,
        out int foundRotation)
    {
        foundOrigin = Vector2Int.zero;
        foundRotation = 0;

        if (!IsUnlocked || itemData == null || !layout.IsCategoryAllowed(itemData.Category))
            return false;

        var maxRotations = allowRotation && itemData.CanRotate ? 4 : 1;

        for (var rot = 0; rot < maxRotations; rot++)
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var candidate = new Vector2Int(x, y);
                    var check = CheckPlacement(itemData, candidate, rot);
                    if (check.Status == InventoryPlacementStatus.Valid)
                    {
                        foundOrigin = candidate;
                        foundRotation = rot;
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public bool TryAutoAdd(ItemSO itemData, int amount, out int remainingAmount)
    {
        remainingAmount = Mathf.Max(0, amount);
        if (!IsUnlocked || itemData == null || remainingAmount <= 0)
            return false;

        if (!layout.IsCategoryAllowed(itemData.Category))
            return false;

        var effectiveMaxStack = GetEffectiveMaxStack(itemData);
        var changed = false;

        if (effectiveMaxStack > 1)
        {
            for (var i = 0; i < items.Count && remainingAmount > 0; i++)
            {
                var existing = items[i];
                if (existing.ItemData != itemData || existing.StackCount >= effectiveMaxStack)
                    continue;

                var toAdd = Mathf.Min(remainingAmount, effectiveMaxStack - existing.StackCount);
                existing.SetStackCount(existing.StackCount + toAdd);
                remainingAmount -= toAdd;
                changed = true;
            }
        }

        while (remainingAmount > 0)
        {
            if (!TryFindFreeSpot(itemData, allowRotation: true, out var origin, out var rotation))
                break;

            var stack = Mathf.Min(remainingAmount, effectiveMaxStack);
            var instance = new InventoryItemInstance(itemData, stack);
            items.Add(instance);
            WriteItemCells(instance, origin, rotation);
            remainingAmount -= stack;
            changed = true;
        }

        if (changed)
            OnGridChanged?.Invoke(this);

        return changed;
    }

    public int CountItem(ItemSO itemData)
    {
        if (itemData == null) return 0;

        var total = 0;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].ItemData == itemData)
                total += items[i].StackCount;
        }

        return total;
    }

    public bool TryConsumeOne(ItemSO itemData)
    {
        if (!IsUnlocked || itemData == null) return false;

        for (var i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i];
            if (item.ItemData != itemData || item.StackCount <= 0)
                continue;

            if (item.StackCount > 1)
            {
                item.SetStackCount(item.StackCount - 1);
            }
            else
            {
                items.RemoveAt(i);
                ClearItemCells(item);
            }

            OnGridChanged?.Invoke(this);
            return true;
        }

        return false;
    }

    public bool CanAutoAddAny(ItemSO itemData)
    {
        if (!IsUnlocked || itemData == null || !layout.IsCategoryAllowed(itemData.Category))
            return false;

        var effectiveMaxStack = GetEffectiveMaxStack(itemData);
        if (effectiveMaxStack > 1)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var existing = items[i];
                if (existing.ItemData == itemData && existing.StackCount < effectiveMaxStack)
                    return true;
            }
        }

        return TryFindFreeSpot(itemData, allowRotation: true, out _, out _);
    }

    public int GetOccupiedCellCount()
    {
        if (!IsUnlocked || cells == null) return 0;

        var occupied = 0;
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (activeMask[x, y] && cells[x, y] != null)
                    occupied++;
            }
        }

        return occupied;
    }

    public int GetTotalAmberValue()
    {
        if (!IsUnlocked) return 0;

        var total = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null || item.ItemData == null || item.ItemData.Category != ItemCategory.Amber)
                continue;

            total += item.StackCount * item.ItemData.AmberValue;
        }

        return total;
    }

    public int ExtractAllAmber()
    {
        if (!IsUnlocked || items.Count == 0) return 0;

        var total = 0;
        var removedAny = false;

        for (var i = items.Count - 1; i >= 0; i--)
        {
            var item = items[i];
            if (item == null || item.ItemData == null || item.ItemData.Category != ItemCategory.Amber)
                continue;

            total += item.StackCount * item.ItemData.AmberValue;
            ClearItemCells(item);
            items.RemoveAt(i);
            removedAny = true;
        }

        if (removedAny)
            OnGridChanged?.Invoke(this);

        return total;
    }

    private bool TryPlaceInternal(InventoryItemInstance item, Vector2Int origin, int rotationSteps)
    {
        var check = CheckPlacement(item.ItemData, origin, rotationSteps, ignoredItem: item, incomingStackCount: item.StackCount);
        if (check.Status != InventoryPlacementStatus.Valid)
            return false;

        items.Add(item);
        WriteItemCells(item, origin, rotationSteps);
        return true;
    }

    private void WriteItemCells(InventoryItemInstance item, Vector2Int origin, int rotationSteps)
    {
        var normalizedRot = item.ItemData.CanRotate
            ? InventoryShapeUtility.NormalizeRotation(rotationSteps)
            : 0;

        item.SetPlacement(origin, normalizedRot);
        InventoryShapeUtility.GetNormalizedCells(item.ItemData, normalizedRot, workShapeBuffer);

        for (var i = 0; i < workShapeBuffer.Count; i++)
        {
            var cell = origin + workShapeBuffer[i];
            cells[cell.x, cell.y] = item;
        }
    }

    private void ClearItemCells(InventoryItemInstance item)
    {
        if (item == null || item.ItemData == null) return;

        InventoryShapeUtility.GetNormalizedCells(item.ItemData, item.RotationSteps, workShapeBuffer);

        for (var i = 0; i < workShapeBuffer.Count; i++)
        {
            var cell = item.Origin + workShapeBuffer[i];
            if (cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height && cells[cell.x, cell.y] == item)
                cells[cell.x, cell.y] = null;
        }
    }
}