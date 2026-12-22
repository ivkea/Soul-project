using System.Collections.Generic;
using UnityEngine;

public abstract class InventoryConfigSO : ScriptableObject
{
    public abstract IReadOnlyList<StartingItemEntry> StartingItems { get; }

    public abstract void CollectLayouts(List<InventoryGridLayout> buffer);
}