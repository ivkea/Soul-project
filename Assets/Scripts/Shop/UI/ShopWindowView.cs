using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopWindowView : MonoBehaviour, IInventoryQuickActionHandler
{
    [Header("Системы")]
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private CurrencyManager currencyManager;
    [SerializeField] private InventoryContainer playerBackpack;
    [SerializeField] private InventoryDragController dragController;

    [Header("Встроенный рюкзак и зона продажи")]
    [SerializeField] private BackpackView embeddedBackpackView;
    [SerializeField] private ShopSellZoneUI sellZoneUI;

    [Header("Витрина товаров")]
    [SerializeField] private ShopOfferCardUI offerCardPrefab;
    [SerializeField] private RectTransform consumablesContainer;
    [SerializeField] private RectTransform modulesContainer;

    [Header("Шапка и кнопка продажи")]
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text discountText;
    [SerializeField] private Button sellAllAmberButton;
    [SerializeField] private Image sellAllAmberButtonImage;
    [SerializeField] private TMP_Text sellAllAmberLabel;
    [SerializeField] private RectTransform layoutRootToRebuild;

    [Header("Цвета кнопки продажи")]
    [SerializeField] private Color activeSellColor = new(0.66f, 0.5f, 0.24f, 1f);
    [SerializeField] private Color disabledSellColor = new(0.18f, 0.19f, 0.25f, 0.95f);

    private readonly List<ShopOfferCardUI> spawnedCards = new();
    private bool cardsBuilt;

    private void OnEnable()
    {
        if (shopManager != null)
            shopManager.OnShopUpdated += RefreshAll;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged += HandleBalanceChanged;

        if (playerBackpack != null)
            playerBackpack.OnContainerChanged += HandleBackpackChanged;

        if (sellAllAmberButton != null)
            sellAllAmberButton.onClick.AddListener(HandleSellAllClicked);

        if (dragController != null)
            dragController.RegisterQuickActionHandler(this);

        if (embeddedBackpackView != null && playerBackpack != null)
            embeddedBackpackView.SetContainer(playerBackpack);

        EnsureCardsBuilt();
        RefreshAll();

        var root = layoutRootToRebuild != null ? layoutRootToRebuild : transform as RectTransform;
        if (root != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }

    private void OnDisable()
    {
        if (shopManager != null)
            shopManager.OnShopUpdated -= RefreshAll;

        if (currencyManager != null)
            currencyManager.OnBalanceChanged -= HandleBalanceChanged;

        if (playerBackpack != null)
            playerBackpack.OnContainerChanged -= HandleBackpackChanged;

        if (sellAllAmberButton != null)
            sellAllAmberButton.onClick.RemoveListener(HandleSellAllClicked);

        if (dragController != null)
            dragController.UnregisterQuickActionHandler(this);
    }

    private void OnDestroy()
    {
        for (var i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                spawnedCards[i].OnBuyClicked -= HandleBuyClicked;
        }
    }

    public bool TryHandleQuickAction(
        InventoryContainer sourceContainer,
        InventoryGrid sourceGrid,
        InventoryItemInstance item)
    {
        if (shopManager == null || sourceGrid == null || item == null)
            return false;

        if (sourceContainer != playerBackpack || !shopManager.CanSellItem(item.ItemData))
            return false;

        if (!sourceGrid.Remove(item))
            return false;

        if (!shopManager.TrySellItemInstance(item))
        {
            sourceContainer.TryRestoreInstance(item);
            return false;
        }

        return true;
    }

    private void EnsureCardsBuilt()
    {
        if (cardsBuilt || shopManager == null || shopManager.Catalog == null || offerCardPrefab == null)
            return;

        cardsBuilt = true;
        var offers = shopManager.Catalog.Offers;

        for (var i = 0; i < offers.Count; i++)
        {
            var offer = offers[i];
            if (offer == null) continue;

            var parent = offer.OfferType == ShopOfferType.ConsumableItem
                ? consumablesContainer
                : modulesContainer;

            if (parent == null) continue;

            var card = Instantiate(offerCardPrefab, parent);
            card.name = $"Offer_{offer.OfferId}";
            card.Setup(offer);
            card.OnBuyClicked += HandleBuyClicked;
            spawnedCards.Add(card);
        }
    }

    private void HandleBalanceChanged(CurrencyType _, int __) => RefreshAll();

    private void HandleBackpackChanged(InventoryContainer _) => RefreshAll();

    private void HandleBuyClicked(ShopOfferConfig offer)
    {
        if (shopManager != null)
            shopManager.TryBuyOffer(offer);
    }

    private void HandleSellAllClicked()
    {
        if (shopManager != null)
            shopManager.SellAllBackpackAmber();
    }

    private void RefreshAll()
    {
        if (balanceText != null && currencyManager != null)
            balanceText.text = $"Янтарь: {currencyManager.GetBalance(CurrencyType.SleepAmber)}";

        if (discountText != null && shopManager != null)
        {
            var discountPct = Mathf.RoundToInt(shopManager.DiscountPercent * 100f);
            var showDiscount = discountPct > 0;
            discountText.gameObject.SetActive(showDiscount);
            if (showDiscount)
                discountText.text = $"Скидка -{discountPct}%";
        }

        if (shopManager != null)
        {
            var bagAmber = shopManager.GetBackpackAmberValue();
            var canSellAll = bagAmber > 0;

            if (sellAllAmberButton != null)
                sellAllAmberButton.interactable = canSellAll;

            if (sellAllAmberButtonImage != null)
                sellAllAmberButtonImage.color = canSellAll ? activeSellColor : disabledSellColor;

            if (sellAllAmberLabel != null)
                sellAllAmberLabel.text = canSellAll
                    ? $"Продать весь янтарь (+{bagAmber})"
                    : "В рюкзаке нет янтаря";

            for (var i = 0; i < spawnedCards.Count; i++)
            {
                var card = spawnedCards[i];
                if (card == null || card.Offer == null) continue;

                var canBuy = shopManager.CanBuyOffer(card.Offer, out var reason);
                card.Refresh(
                    shopManager.GetOfferPrice(card.Offer),
                    canBuy,
                    shopManager.IsSoldOut(card.Offer),
                    reason);
            }
        }
    }
}