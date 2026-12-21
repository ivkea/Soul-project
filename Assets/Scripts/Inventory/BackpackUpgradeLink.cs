using UnityEngine;

public class BackpackUpgradeLink : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private InventoryContainer backpackContainer;

    [Header("Стартовое состояние (до прокачки в дереве)")]
    [Range(0, 3)]
    [SerializeField] private int baseRank = 0;
    [SerializeField] private bool baseRightPouchUnlocked = false;

    private void Reset()
    {
        backpackContainer = GetComponent<InventoryContainer>();
    }

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated += SyncFromTree;
    }

    private void Start()
    {
        SyncFromTree();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated -= SyncFromTree;
    }

    public void SyncFromTree()
    {
        if (backpackContainer == null) return;

        var bonusRank = treeManager != null
            ? Mathf.RoundToInt(treeManager.GetTotalStatBonus(StatType.BackpackRank))
            : 0;

        var rightPouchBonus = treeManager != null
            ? treeManager.GetTotalStatBonus(StatType.RightPouchUnlock)
            : 0f;

        var targetRank = Mathf.Max(0, baseRank + bonusRank);
        var unlockRightPouch = baseRightPouchUnlocked || rightPouchBonus >= 1f;

        backpackContainer.ApplyBackpackUpgrade(targetRank, unlockRightPouch);
    }
}