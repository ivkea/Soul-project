using UnityEngine;

public interface IInventoryDropTarget
{
    InventoryDropResult TryHandleDrop(InventoryItemInstance item, Vector2 screenPosition, Camera eventCamera);
}