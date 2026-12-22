using System.Collections.Generic;
using UnityEngine;

public class HotbarView : MonoBehaviour, IInventoryDropTarget
{
    [Header("Системы")]
    [SerializeField] private InventoryHotbar hotbar;
    [SerializeField] private InventoryDragController dragController;

    [Header("UI слотов")]
    [SerializeField] private HotbarSlotUI slotPrefab;
    [SerializeField] private RectTransform slotsContainer;

    private readonly List<HotbarSlotUI> spawnedSlots = new();

    private void OnEnable()
    {
        if (hotbar != null)
            hotbar.OnHotbarChanged += RefreshAll;

        if (dragController != null)
            dragController.RegisterExternalDropTarget(this);

        EnsureSlotsBuilt();
        RefreshAll();
    }

    private void OnDisable()
    {
        if (hotbar != null)
            hotbar.OnHotbarChanged -= RefreshAll;

        if (dragController != null)
            dragController.UnregisterExternalDropTarget(this);
    }

    private void OnDestroy()
    {
        for (var i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] == null) continue;
            spawnedSlots[i].OnLeftClicked -= HandleSlotLeftClicked;
            spawnedSlots[i].OnRightClicked -= HandleSlotRightClicked;
        }
    }

    public InventoryDropResult TryHandleDrop(InventoryItemInstance item, Vector2 screenPosition, Camera eventCamera)
    {
        if (hotbar == null || item == null || item.ItemData == null)
            return InventoryDropResult.NotHandled;

        if (!item.ItemData.CanAssignToHotbar)
            return InventoryDropResult.NotHandled;

        for (var i = 0; i < spawnedSlots.Count; i++)
        {
            var slot = spawnedSlots[i];
            if (slot == null || slot.RectTransform == null) continue;

            if (RectTransformUtility.RectangleContainsScreenPoint(slot.RectTransform, screenPosition, eventCamera))
            {
                return hotbar.AssignSlot(i, item.ItemData)
                    ? InventoryDropResult.HandledKeepItem
                    : InventoryDropResult.NotHandled;
            }
        }

        return InventoryDropResult.NotHandled;
    }

    private void EnsureSlotsBuilt()
    {
        if (hotbar == null || slotPrefab == null || slotsContainer == null) return;
        if (spawnedSlots.Count == hotbar.SlotCount) return;

        for (var i = slotsContainer.childCount - 1; i >= 0; i--)
            Destroy(slotsContainer.GetChild(i).gameObject);

        spawnedSlots.Clear();

        for (var i = 0; i < hotbar.SlotCount; i++)
        {
            var slot = Instantiate(slotPrefab, slotsContainer);
            slot.name = $"HotbarSlot_{i + 1}";
            slot.Setup(i, (i + 1).ToString());
            slot.OnLeftClicked += HandleSlotLeftClicked;
            slot.OnRightClicked += HandleSlotRightClicked;
            spawnedSlots.Add(slot);
        }
    }

    private void RefreshAll()
    {
        if (hotbar == null) return;

        for (var i = 0; i < spawnedSlots.Count; i++)
            spawnedSlots[i].Refresh(hotbar.GetSlotItem(i), hotbar.GetSlotItemCount(i));
    }

    private void HandleSlotLeftClicked(int slotIndex)
    {
        if (hotbar == null) return;

        if (dragController != null && dragController.IsHoldingItem)
        {
            var held = dragController.HeldItem;
            if (held != null && held.ItemData != null && held.ItemData.CanAssignToHotbar)
            {
                hotbar.AssignSlot(slotIndex, held.ItemData);
                dragController.CancelActiveDrag();
            }

            return;
        }

        hotbar.TryUseSlot(slotIndex);
    }

    private void HandleSlotRightClicked(int slotIndex)
    {
        if (hotbar == null) return;
        if (dragController != null && dragController.IsHoldingItem) return;

        hotbar.ClearSlot(slotIndex);
    }
}