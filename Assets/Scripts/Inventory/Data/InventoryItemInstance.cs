using UnityEngine;

public class InventoryItemInstance
{
    private static int nextInstanceId = 1;

    public int InstanceId { get; }
    public ItemSO ItemData { get; }
    public int StackCount { get; private set; }
    public Vector2Int Origin { get; private set; }
    public int RotationSteps { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        nextInstanceId = 1;
    }

    public InventoryItemInstance(ItemSO itemData, int stackCount = 1)
    {
        InstanceId = nextInstanceId++;
        ItemData = itemData;
        StackCount = Mathf.Max(1, stackCount);
        Origin = Vector2Int.zero;
        RotationSteps = 0;
    }

    public void SetPlacement(Vector2Int origin, int rotationSteps)
    {
        Origin = origin;
        RotationSteps = ItemData != null && ItemData.CanRotate
            ? InventoryShapeUtility.NormalizeRotation(rotationSteps)
            : 0;
    }

    public void SetStackCount(int count)
    {
        StackCount = Mathf.Max(0, count);
    }
}