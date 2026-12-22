public readonly struct InventoryPlacementCheck
{
    public InventoryPlacementStatus Status { get; }
    public InventoryItemInstance BlockingItem { get; }

    public InventoryPlacementCheck(InventoryPlacementStatus status, InventoryItemInstance blockingItem = null)
    {
        Status = status;
        BlockingItem = blockingItem;
    }
}