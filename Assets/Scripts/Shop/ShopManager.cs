using System;
using System.Collections.Generic;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private ShopCatalogSO catalog;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private InventoryContainer playerBackpack;
    [SerializeField] private ModuleInventory moduleInventory;
    [SerializeField] private UpgradeTreeManager treeManager;

    private readonly Dictionary<string, int> purchaseCounts = new();
    private float discountPercent;

    public ShopCatalogSO Catalog => catalog;
    public float DiscountPercent => discountPercent;

    public event Action OnShopUpdated;
    public event Action<ShopOfferConfig, int> OnOfferPurchased;
    public event Action<int> OnAmberSold;

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
    }

    public int GetPurchasedCount(ShopOfferConfig offer)
    {
        if (offer == null) return 0;
        return purchaseCounts.TryGetValue(offer.OfferId, out var count) ? count : 0;
    }

    public bool IsSoldOut(ShopOfferConfig offer)
    {
        if (offer == null) return true;
        return offer.MaxPurchases > 0 && GetPurchasedCount(offer) >= offer.MaxPurchases;
    }

    public int GetOfferPrice(ShopOfferConfig offer)
    {
        if (offer == null) return 0;
        return offer.GetPrice(GetPurchasedCount(offer), discountPercent);
    }

    public bool CanBuyOffer(ShopOfferConfig offer, out string blockReason)
    {
        blockReason = string.Empty;
        if (offer == null)
        {
            blockReason = "Нет товара";
            return false;
        }

        if (IsSoldOut(offer))
        {
            blockReason = "Распродано";
            return false;
        }

        if (offer.OfferType == ShopOfferType.ConsumableItem)
        {
            if (offer.ItemData == null || playerBackpack == null)
            {
                blockReason = "Недоступно";
                return false;
            }

            if (!playerBackpack.CanAutoAddAny(offer.ItemData))
            {
                blockReason = "Нет места в рюкзаке";
                return false;
            }
        }
        else if (offer.ModuleData == null || moduleInventory == null)
        {
            blockReason = "Недоступно";
            return false;
        }

        var price = GetOfferPrice(offer);
        if (currencyManager == null || !currencyManager.CanAfford(CurrencyType.SleepAmber, price))
        {
            blockReason = "Недостаточно янтаря";
            return false;
        }

        return true;
    }

    public bool TryBuyOffer(ShopOfferConfig offer)
    {
        if (!CanBuyOffer(offer, out _)) return false;

        var price = GetOfferPrice(offer);
        if (!currencyManager.TrySpend(CurrencyType.SleepAmber, price))
            return false;

        if (offer.OfferType == ShopOfferType.ConsumableItem)
        {
            if (!playerBackpack.TryAutoAdd(offer.ItemData, 1, out _))
            {
                currencyManager.AddCurrency(CurrencyType.SleepAmber, price);
                return false;
            }
        }
        else
        {
            moduleInventory.Add(offer.ModuleData, 1);
        }

        purchaseCounts[offer.OfferId] = GetPurchasedCount(offer) + 1;
        OnOfferPurchased?.Invoke(offer, price);
        OnShopUpdated?.Invoke();
        return true;
    }

    public int GetBackpackAmberValue() =>
        playerBackpack != null ? playerBackpack.GetTotalAmberValue() : 0;

    public int SellAllBackpackAmber()
    {
        if (playerBackpack == null || currencyManager == null) return 0;

        var earned = playerBackpack.ExtractAllAmber();
        if (earned <= 0) return 0;

        currencyManager.AddCurrency(CurrencyType.SleepAmber, earned);
        OnAmberSold?.Invoke(earned);
        OnShopUpdated?.Invoke();
        return earned;
    }

    public bool CanSellItem(ItemSO itemData) =>
        itemData != null && itemData.Category == ItemCategory.Amber && itemData.AmberValue > 0;

    public bool TrySellItemInstance(InventoryItemInstance item)
    {
        if (item == null || !CanSellItem(item.ItemData) || currencyManager == null)
            return false;

        var earned = item.StackCount * item.ItemData.AmberValue;
        if (earned <= 0) return false;

        currencyManager.AddCurrency(CurrencyType.SleepAmber, earned);
        OnAmberSold?.Invoke(earned);
        OnShopUpdated?.Invoke();
        return true;
    }

    private void RefreshStatsFromTree()
    {
        discountPercent = treeManager != null
            ? Mathf.Clamp(treeManager.GetTotalStatBonus(StatType.ShopDiscount), 0f, 0.5f)
            : 0f;

        OnShopUpdated?.Invoke();
    }
}