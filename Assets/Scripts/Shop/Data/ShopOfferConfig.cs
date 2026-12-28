using System;
using UnityEngine;

[Serializable]
public class ShopOfferConfig
{
    [SerializeField] private string offerId;
    [SerializeField] private string displayName;
    [TextArea(1, 3)]
    [SerializeField] private string description;
    [SerializeField] private ShopOfferType offerType = ShopOfferType.ConsumableItem;
    [SerializeField] private ItemSO itemData;
    [SerializeField] private OpticalModuleSO moduleData;

    [Header("Цена в Сонном янтаре")]
    [Min(1)]
    [SerializeField] private int basePrice = 25;
    [Min(0)]
    [Tooltip("На сколько растёт цена после каждой покупки (0 = фиксированная цена).")]
    [SerializeField] private int priceStep = 0;
    [Min(0)]
    [Tooltip("0 = без ограничения количества покупок.")]
    [SerializeField] private int maxPurchases = 0;

    public string OfferId => string.IsNullOrEmpty(offerId) ? ResolveFallbackId() : offerId;
    public string DisplayName => !string.IsNullOrEmpty(displayName) ? displayName : ResolveFallbackName();
    public string Description => description;
    public ShopOfferType OfferType => offerType;
    public ItemSO ItemData => itemData;
    public OpticalModuleSO ModuleData => moduleData;
    public int BasePrice => Mathf.Max(1, basePrice);
    public int PriceStep => Mathf.Max(0, priceStep);
    public int MaxPurchases => Mathf.Max(0, maxPurchases);

    public Sprite Icon => offerType == ShopOfferType.ConsumableItem
        ? (itemData != null ? itemData.Icon : null)
        : (moduleData != null ? moduleData.Icon : null);

    public string DestinationLabel => offerType == ShopOfferType.ConsumableItem
        ? "В рюкзак"
        : "На пульт Маяка";

    public int GetPrice(int purchasedCount, float discountPercent)
    {
        var raw = BasePrice + PriceStep * Mathf.Max(0, purchasedCount);
        var mult = Mathf.Clamp(1f - discountPercent, 0.1f, 1f);
        return Mathf.Max(1, Mathf.RoundToInt(raw * mult));
    }

    private string ResolveFallbackId()
    {
        if (offerType == ShopOfferType.ConsumableItem && itemData != null)
            return $"item_{itemData.ItemId}";
        if (offerType == ShopOfferType.OpticalModule && moduleData != null)
            return $"mod_{moduleData.name}";
        return "offer";
    }

    private string ResolveFallbackName()
    {
        if (offerType == ShopOfferType.ConsumableItem && itemData != null)
            return itemData.DisplayName;
        if (offerType == ShopOfferType.OpticalModule && moduleData != null)
            return moduleData.DisplayName;
        return "Товар";
    }
}