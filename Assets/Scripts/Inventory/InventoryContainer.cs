using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class InventoryContainer : MonoBehaviour
{
    [Header("Конфиг (заполни один из двух)")]
    [SerializeField] private BackpackConfigSO backpackConfig;
    [SerializeField] private StorageConfigSO storageConfig;

    [Header("Состояние рюкзака (для BackpackConfigSO)")]
    [Range(0, 3)]
    [SerializeField] private int currentBackpackRank = 0;
    [SerializeField] private bool rightPouchUnlocked = false;

    private readonly List<InventoryGrid> grids = new();
    private readonly Dictionary<string, InventoryGrid> gridsById = new();
    private readonly List<InventoryGrid> priorityOrder = new();
    private bool isInitialized;

    public IReadOnlyList<InventoryGrid> Grids
    {
        get
        {
            EnsureInitialized();
            return grids;
        }
    }

    public int CurrentBackpackRank => currentBackpackRank;
    public bool RightPouchUnlocked => rightPouchUnlocked;
    public BackpackConfigSO BackpackConfig => backpackConfig;

    public event Action<InventoryContainer> OnContainerChanged;
    public event Action<InventoryContainer> OnLayoutRebuilt;
    public event Action<ItemSO, int> OnItemsOverflowed;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (backpackConfig != null)
        {
            BuildBackpackGrids();
            PopulateStartingItems(backpackConfig.StartingItems);
        }
        else if (storageConfig != null)
        {
            BuildStorageGrid();
            PopulateStartingItems(storageConfig.StartingItems);
        }
    }

    public bool TryGetGrid(string compartmentId, out InventoryGrid grid)
    {
        EnsureInitialized();
        return gridsById.TryGetValue(compartmentId, out grid);
    }

    public void ApplyBackpackUpgrade(int rankIndex, bool unlockRightPouch)
    {
        EnsureInitialized();
        if (backpackConfig == null) return;

        var clampedRank = Mathf.Clamp(rankIndex, 0, Mathf.Max(0, backpackConfig.Ranks.Count - 1));
        if (currentBackpackRank == clampedRank && rightPouchUnlocked == unlockRightPouch && grids.Count > 0)
            return;

        currentBackpackRank = clampedRank;
        rightPouchUnlocked = unlockRightPouch;

        var rankConfig = backpackConfig.GetRankConfig(currentBackpackRank);
        if (rankConfig == null) return;

        var displaced = new List<InventoryItemInstance>();
        ApplyOrCreateGrid(rankConfig.MainCompartment, displaced);
        ApplyOrCreateGrid(rankConfig.LeftPouch, displaced);

        if (rankConfig.RightPouch != null)
        {
            var rightLayout = rankConfig.RightPouch.CreateCopy(
                rankConfig.RightPouch.IsUnlocked || rightPouchUnlocked);
            ApplyOrCreateGrid(rightLayout, displaced);
        }

        ApplyOrCreateGrid(rankConfig.SidePouch, displaced);

        RebuildPriorityOrder();

        for (var i = 0; i < displaced.Count; i++)
        {
            var item = displaced[i];
            if (item == null || item.ItemData == null) continue;

            TryAutoAdd(item.ItemData, item.StackCount, out var remaining);
            if (remaining > 0)
            {
                Debug.LogWarning(
                    $"[InventoryContainer] Не удалось разместить вытесненный предмет '{item.ItemData.DisplayName}' x{remaining} после перестройки сетки.",
                    this);
                OnItemsOverflowed?.Invoke(item.ItemData, remaining);
            }
        }

        OnLayoutRebuilt?.Invoke(this);
        OnContainerChanged?.Invoke(this);
    }

    public bool TryAutoAdd(ItemSO itemData, int amount, out int remainingAmount)
    {
        EnsureInitialized();
        remainingAmount = Mathf.Max(0, amount);
        if (itemData == null || remainingAmount <= 0) return false;

        var anyAdded = false;

        for (var i = 0; i < priorityOrder.Count && remainingAmount > 0; i++)
        {
            var grid = priorityOrder[i];
            if (!grid.IsUnlocked) continue;

            if (grid.TryAutoAdd(itemData, remainingAmount, out remainingAmount))
                anyAdded = true;
        }

        return anyAdded;
    }

    public bool TryRestoreInstance(InventoryItemInstance item, InventoryGrid skipGrid = null)
    {
        EnsureInitialized();
        if (item == null || item.ItemData == null || item.StackCount <= 0) return false;

        for (var i = 0; i < priorityOrder.Count; i++)
        {
            var grid = priorityOrder[i];
            if (grid == skipGrid || !grid.IsUnlocked) continue;

            if (grid.TryStackIntoExisting(item))
                return true;
        }

        for (var i = 0; i < priorityOrder.Count; i++)
        {
            var grid = priorityOrder[i];
            if (grid == skipGrid || !grid.IsUnlocked) continue;

            if (grid.TryPlaceOrSplitInstance(item))
                return true;
        }

        return item.StackCount <= 0;
    }

    public int CountItem(ItemSO itemData)
    {
        EnsureInitialized();
        if (itemData == null) return 0;

        var total = 0;
        for (var i = 0; i < grids.Count; i++)
        {
            if (grids[i].IsUnlocked)
                total += grids[i].CountItem(itemData);
        }

        return total;
    }

    public bool TryConsumeOne(ItemSO itemData)
    {
        EnsureInitialized();
        if (itemData == null) return false;

        for (var i = priorityOrder.Count - 1; i >= 0; i--)
        {
            var grid = priorityOrder[i];
            if (grid.IsUnlocked && !grid.IsProtectedOnDeath && grid.TryConsumeOne(itemData))
                return true;
        }

        for (var i = priorityOrder.Count - 1; i >= 0; i--)
        {
            var grid = priorityOrder[i];
            if (grid.IsUnlocked && grid.IsProtectedOnDeath && grid.TryConsumeOne(itemData))
                return true;
        }

        return false;
    }

    public int GetTotalUnlockedCells()
    {
        EnsureInitialized();

        var total = 0;
        for (var i = 0; i < grids.Count; i++)
        {
            if (grids[i].IsUnlocked)
                total += grids[i].ActiveCellCount;
        }

        return total;
    }

    public void ClearUnprotectedGrids()
    {
        EnsureInitialized();

        for (var i = 0; i < grids.Count; i++)
        {
            if (!grids[i].IsProtectedOnDeath)
                grids[i].Clear();
        }
    }

    private void BuildBackpackGrids()
    {
        var rankConfig = backpackConfig.GetRankConfig(currentBackpackRank);
        if (rankConfig == null) return;

        ApplyOrCreateGrid(rankConfig.MainCompartment, null);
        ApplyOrCreateGrid(rankConfig.LeftPouch, null);

        if (rankConfig.RightPouch != null)
        {
            var rightLayout = rankConfig.RightPouch.CreateCopy(
                rankConfig.RightPouch.IsUnlocked || rightPouchUnlocked);
            ApplyOrCreateGrid(rightLayout, null);
        }

        ApplyOrCreateGrid(rankConfig.SidePouch, null);
        RebuildPriorityOrder();
    }

    private void BuildStorageGrid()
    {
        if (storageConfig.StorageLayout == null) return;

        ApplyOrCreateGrid(storageConfig.StorageLayout, null);
        RebuildPriorityOrder();
    }

    private void ApplyOrCreateGrid(InventoryGridLayout layout, List<InventoryItemInstance> displaced)
    {
        if (layout == null || string.IsNullOrEmpty(layout.CompartmentId)) return;

        if (gridsById.TryGetValue(layout.CompartmentId, out var existing))
        {
            existing.ApplyLayout(layout, displaced);
            return;
        }

        var created = new InventoryGrid(layout);
        created.OnGridChanged += HandleSubGridChanged;
        grids.Add(created);
        gridsById[layout.CompartmentId] = created;
    }

    private void PopulateStartingItems(IReadOnlyList<StartingItemEntry> entries)
    {
        if (entries == null) return;

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (entry.item == null || entry.count <= 0) continue;

            TryAutoAdd(entry.item, entry.count, out _);
        }
    }

    private void RebuildPriorityOrder()
    {
        priorityOrder.Clear();
        priorityOrder.AddRange(grids);
        priorityOrder.Sort((a, b) => b.AutoPickupPriority.CompareTo(a.AutoPickupPriority));
    }

    private void HandleSubGridChanged(InventoryGrid _)
    {
        OnContainerChanged?.Invoke(this);
    }

    [ContextMenu("Debug: Вывести состав в консоль")]
    private void DebugLogState()
    {
        EnsureInitialized();

        var sb = new StringBuilder();
        sb.AppendLine($"[{name}] Всего открытых клеток: {GetTotalUnlockedCells()}");

        for (var i = 0; i < grids.Count; i++)
        {
            var grid = grids[i];
            sb.Append($"• {grid.DisplayName} ({grid.CompartmentId}): ");
            sb.Append(grid.IsUnlocked ? $"{grid.Width}x{grid.Height} ({grid.ActiveCellCount} кл.)" : "ЗАКРЫТО");
            sb.AppendLine($" | предметов: {grid.Items.Count}");

            for (var j = 0; j < grid.Items.Count; j++)
            {
                var item = grid.Items[j];
                sb.AppendLine($"    - {item.ItemData.DisplayName} x{item.StackCount} @ {item.Origin}, rot={item.RotationSteps}");
            }
        }

        Debug.Log(sb.ToString(), this);
    }
}