using UnityEngine;

public interface IInventoryDropTarget
{
    bool TryHandleDrop(InventoryItemInstance item, Vector2 screenPosition, Camera eventCamera);
}