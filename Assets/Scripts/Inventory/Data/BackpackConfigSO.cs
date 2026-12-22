using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BackpackConfig", menuName = "Inventory/Backpack Config")]
public class BackpackConfigSO : InventoryConfigSO
{
    [Header("Ранги рюкзака (0 = Старт, 1..3 = апгрейды дерева)")]
    [SerializeField] private List<BackpackRankConfig> ranks = new();

    [Header("Хотбар (быстрые слоты)")]
    [Min(1)]
    [SerializeField] private int hotbarSlotCount = 3;

    [Header("Стартовые предметы (для тестов)")]
    [SerializeField] private List<StartingItemEntry> startingItems = new();

    public IReadOnlyList<BackpackRankConfig> Ranks => ranks;
    public int HotbarSlotCount => Mathf.Max(1, hotbarSlotCount);
    public override IReadOnlyList<StartingItemEntry> StartingItems => startingItems;

    public BackpackRankConfig GetRankConfig(int rankIndex)
    {
        if (ranks == null || ranks.Count == 0)
            return null;

        var clamped = Mathf.Clamp(rankIndex, 0, ranks.Count - 1);
        return ranks[clamped];
    }

    public override void CollectLayouts(List<InventoryGridLayout> buffer)
    {
        CollectLayoutsForRank(0, unlockRightPouch: false, buffer);
    }

    public void CollectLayoutsForRank(int rankIndex, bool unlockRightPouch, List<InventoryGridLayout> buffer)
    {
        var rankConfig = GetRankConfig(rankIndex);
        if (rankConfig != null)
            rankConfig.CollectLayouts(unlockRightPouch, buffer);
    }

    private void Reset()
    {
        ranks = new List<BackpackRankConfig>
        {
            CreateDefaultRank("Старт", mainHeight: 6, leftHeight: 2),
            CreateDefaultRank("Ранг I", mainHeight: 7, leftHeight: 2),
            CreateDefaultRank("Ранг II", mainHeight: 8, leftHeight: 3),
            CreateDefaultRank("Ранг III", mainHeight: 9, leftHeight: 3)
        };
    }

    private static BackpackRankConfig CreateDefaultRank(string name, int mainHeight, int leftHeight)
    {
        return new BackpackRankConfig(
            name,
            new InventoryGridLayout(InventoryCompartmentIds.Main, "Основной отсек", 5, mainHeight, isUnlocked: true, cutBottomCorners: true),
            new InventoryGridLayout(InventoryCompartmentIds.LeftPouch, "Левый мешочек", 3, leftHeight, isUnlocked: true),
            new InventoryGridLayout(InventoryCompartmentIds.RightPouch, "Правый мешочек", 2, 2, isUnlocked: false),
            new InventoryGridLayout(InventoryCompartmentIds.SidePouch, "Боковой мешочек", 2, 5, isUnlocked: true));
    }
}