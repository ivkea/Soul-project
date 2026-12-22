using UnityEngine;

public class PlayerConsumableHandler : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private InventoryHotbar hotbar;
    [SerializeField] private PlayerOilSystem playerOil;

    [Header("Правила")]
    [SerializeField] private bool allowOilRestoreInLobby = false;

    private void Reset()
    {
        hotbar = GetComponent<InventoryHotbar>();
        playerOil = GetComponent<PlayerOilSystem>();
    }

    private void OnEnable()
    {
        if (hotbar == null) return;

        hotbar.RegisterUseValidator(CanUseItem);
        hotbar.OnItemUsed += HandleItemUsed;
    }

    private void OnDisable()
    {
        if (hotbar == null) return;

        hotbar.UnregisterUseValidator(CanUseItem);
        hotbar.OnItemUsed -= HandleItemUsed;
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
            playerOil.TryRestoreOil(item.OilRestoreAmount);
    }
}