public readonly struct InventoryPlacementCheck
{
    public InventoryPlacementStatus Status { get; }
    public InventoryItemInstance BlockingItem { get; }

    public bool IsValidForDrop =>
        Status == InventoryPlacementStatus.Valid
        || Status == InventoryPlacementStatus.CanStack
        || Status == InventoryPlacementStatus.CanSwap;

    public InventoryPlacementCheck(InventoryPlacementStatus status, InventoryItemInstance blockingItem = null)
    {
        Status = status;
        BlockingItem = blockingItem;
    }
}