using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StorageConfig", menuName = "Inventory/Storage Config")]
public class StorageConfigSO : ScriptableObject
{
    [Header("Сетка Сундука")]
    [SerializeField]
    private InventoryGridLayout storageLayout =
        new("storage", "Хранилище", 6, 6, isUnlocked: true);

    [Header("Стартовые предметы в Сундуке")]
    [SerializeField] private List<StartingItemEntry> startingItems = new();

    public InventoryGridLayout StorageLayout => storageLayout;
    public IReadOnlyList<StartingItemEntry> StartingItems => startingItems;
}