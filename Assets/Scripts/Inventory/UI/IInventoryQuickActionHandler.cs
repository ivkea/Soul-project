public interface IInventoryQuickActionHandler
{
    bool TryHandleQuickAction(
        InventoryContainer sourceContainer,
        InventoryGrid sourceGrid,
        InventoryItemInstance item);
}