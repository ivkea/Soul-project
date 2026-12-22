using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StorageConfig", menuName = "Inventory/Storage Config")]
public class StorageConfigSO : InventoryConfigSO
{
    [Header("Сетка Сундука")]
    [SerializeField]
    private InventoryGridLayout storageLayout =
        new(InventoryCompartmentIds.Storage, "Хранилище", 6, 6, isUnlocked: true);

    [Header("Стартовые предметы в Сундуке")]
    [SerializeField] private List<StartingItemEntry> startingItems = new();

    public InventoryGridLayout StorageLayout => storageLayout;
    public override IReadOnlyList<StartingItemEntry> StartingItems => startingItems;

    public override void CollectLayouts(List<InventoryGridLayout> buffer)
    {
        if (buffer != null && storageLayout != null)
            buffer.Add(storageLayout);
    }
}