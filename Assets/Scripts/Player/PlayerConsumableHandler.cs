using UnityEngine;

public class PlayerConsumableHandler : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private InventoryHotbar hotbar;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private UpgradeTreeManager treeManager;

    [Header("Правила")]
    [SerializeField] private bool allowOilRestoreInLobby = false;

    private float oilRestoreBonus;

    private void Reset()
    {
        hotbar = GetComponent<InventoryHotbar>();
        playerOil = GetComponent<PlayerOilSystem>();
    }

    private void OnEnable()
    {
        if (hotbar != null)
        {
            hotbar.RegisterUseValidator(CanUseItem);
            hotbar.OnItemUsed += HandleItemUsed;
        }

        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    private void OnDisable()
    {
        if (hotbar != null)
        {
            hotbar.UnregisterUseValidator(CanUseItem);
            hotbar.OnItemUsed -= HandleItemUsed;
        }

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
    }

    private bool CanUseItem(ItemSO item)
    {
        if (item == null) return false;

        if (item.OilRestoreAmount > 0f)
        {
            if (playerOil == null || !playerOil.CanRestoreOil)
                return false;

            if (!allowOilRestoreInLobby && !playerOil.IsDraining)
                return false;
        }

        return true;
    }

    private void HandleItemUsed(ItemSO item)
    {
        if (item == null) return;

        if (item.OilRestoreAmount > 0f && playerOil != null)
        {
            var finalRestore = item.OilRestoreAmount * (1f + oilRestoreBonus);
            playerOil.TryRestoreOil(finalRestore);
        }
    }

    private void RefreshStatsFromTree()
    {
        oilRestoreBonus = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.ConsumableOilRestoreBonus))
            : 0f;
    }
}