// [INDROWSE-20] 42. Один компонент на предложение магазина. Плата только Сонным янтарём.
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class IndrowseShopOffer : MonoBehaviour
{
    [SerializeField] private UpgradeTreeManager tree;
    [SerializeField] private CurrencyManager wallet;
    [Min(1)] [SerializeField] private int basePrice = 10;
    [Header("Заполнить одну пару полей. Расходник или модуль")]
    [SerializeField] private InventoryContainer backpack;
    [SerializeField] private ItemSO consumable;
    [SerializeField] private ModuleInventory modules;
    [SerializeField] private OpticalModuleSO module;
    [SerializeField] private UnityEvent<string> onPriceChanged = new();

    private bool buying;
    public int Price => IndrowseRules.ShopPrice(basePrice, tree.Bonus(StatType.ShopDiscount));

    private void OnEnable()
    {
        if (tree != null) tree.OnStatsRecalculated += ShowPrice;
        ShowPrice();
    }

    private void OnDisable()
    {
        if (tree != null) tree.OnStatsRecalculated -= ShowPrice;
    }

    private void ShowPrice() => onPriceChanged?.Invoke(Price.ToString());
    public void Buy() => TryBuy();

    public bool TryBuy()
    {
        if (buying || wallet == null || (module == null) == (consumable == null)) return false;
        if (module != null && modules == null) return false;
        if (consumable != null && (backpack == null || consumable.Category != ItemCategory.Consumable))
            return false;

        buying = true;
        try
        {
            var price = Price;
            if (!wallet.TrySpend(CurrencyType.SleepAmber, price)) return false;
            if (module != null)
            {
                modules.Add(module);
                return true;
            }
            if (backpack.TryAutoAdd(consumable, 1, out var remaining) && remaining == 0) return true;
            // Заполненный рюкзак не должен стоить игроку янтаря.
            wallet.AddCurrency(CurrencyType.SleepAmber, price);
            return false;
        }
        finally
        {
            buying = false;
        }
    }
}
// [/INDROWSE-20]
