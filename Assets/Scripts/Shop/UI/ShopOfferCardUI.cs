using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopOfferCardUI : MonoBehaviour
{
    [Header("Элементы карточки")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button buyButton;
    [SerializeField] private Image buyButtonImage;
    [SerializeField] private TMP_Text buyButtonLabel;

    [Header("Спокойная палитра")]
    [SerializeField] private Color activeButtonColor = new(0.66f, 0.5f, 0.24f, 1f);
    [SerializeField] private Color disabledButtonColor = new(0.18f, 0.19f, 0.25f, 0.95f);
    [SerializeField] private Color activeTextColor = new(0.93f, 0.9f, 0.84f, 1f);
    [SerializeField] private Color mutedTextColor = new(0.64f, 0.64f, 0.7f, 1f);
    [SerializeField] private Color affordablePriceColor = new(0.86f, 0.72f, 0.44f, 1f);
    [SerializeField] private Color unaffordablePriceColor = new(0.76f, 0.44f, 0.44f, 1f);

    private ShopOfferConfig offer;

    public ShopOfferConfig Offer => offer;

    public event Action<ShopOfferConfig> OnBuyClicked;

    private void OnEnable()
    {
        if (buyButton != null)
            buyButton.onClick.AddListener(HandleBuyClicked);
    }

    private void OnDisable()
    {
        if (buyButton != null)
            buyButton.onClick.RemoveListener(HandleBuyClicked);
    }

    public void Setup(ShopOfferConfig offerConfig)
    {
        offer = offerConfig;
        if (offer == null) return;

        if (titleText != null)
            titleText.text = offer.DisplayName;

        if (subtitleText != null)
        {
            subtitleText.text = string.IsNullOrEmpty(offer.Description)
                ? offer.DestinationLabel
                : $"{offer.DestinationLabel} • {offer.Description}";
        }

        if (iconImage != null)
        {
            var hasIcon = offer.Icon != null;
            iconImage.gameObject.SetActive(hasIcon);
            iconImage.sprite = hasIcon ? offer.Icon : null;
            iconImage.preserveAspect = true;
        }
    }

    public void Refresh(int price, bool canBuy, bool isSoldOut, string blockReason)
    {
        if (priceText != null)
        {
            priceText.text = isSoldOut ? "—" : $"{price}";
            priceText.color = canBuy ? affordablePriceColor : unaffordablePriceColor;
        }

        if (buyButton != null)
            buyButton.interactable = canBuy;

        if (buyButtonImage != null)
            buyButtonImage.color = canBuy ? activeButtonColor : disabledButtonColor;

        if (buyButtonLabel != null)
        {
            buyButtonLabel.text = canBuy
                ? "Купить"
                : !string.IsNullOrEmpty(blockReason) ? blockReason : "Недоступно";
            buyButtonLabel.color = canBuy ? activeTextColor : mutedTextColor;
        }
    }

    private void HandleBuyClicked()
    {
        if (offer != null)
            OnBuyClicked?.Invoke(offer);
    }
}