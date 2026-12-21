using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BackpackConfig", menuName = "Inventory/Backpack Config")]
public class BackpackConfigSO : ScriptableObject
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
    public IReadOnlyList<StartingItemEntry> StartingItems => startingItems;

    public BackpackRankConfig GetRankConfig(int rankIndex)
    {
        if (ranks == null || ranks.Count == 0)
            return null;

        var clamped = Mathf.Clamp(rankIndex, 0, ranks.Count - 1);
        return ranks[clamped];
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
            new InventoryGridLayout("main", "Основной отсек", 5, mainHeight, isUnlocked: true, cutBottomCorners: true),
            new InventoryGridLayout("left_pouch", "Левый мешочек", 3, leftHeight, isUnlocked: true),
            new InventoryGridLayout("right_pouch", "Правый мешочек", 2, 2, isUnlocked: false),
            new InventoryGridLayout("side_pouch", "Боковой мешочек", 2, 5, isUnlocked: true));
    }
}