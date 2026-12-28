using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeNodeInspectorUI : MonoBehaviour
{
    [Header("Корни состояний")]
    [SerializeField] private GameObject contentRoot;
    [SerializeField] private GameObject emptyStateRoot;

    [Header("Элементы карточки узла")]
    [SerializeField] private Image iconImage;
    [SerializeField] private Image branchAccentImage;
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text branchText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private GameObject keystoneTag;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text effectsText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text statusText;

    [Header("Кнопка покупки")]
    [SerializeField] private Button upgradeButton;
    [SerializeField] private Image upgradeButtonImage;
    [SerializeField] private TMP_Text upgradeButtonLabel;

    [Header("Спокойная палитра")]
    [SerializeField] private Color primaryTextColor = new(0.93f, 0.9f, 0.84f, 1f);
    [SerializeField] private Color mutedTextColor = new(0.64f, 0.64f, 0.7f, 1f);
    [SerializeField] private Color accentTextColor = new(0.86f, 0.68f, 0.35f, 1f);
    [SerializeField] private Color dividerColor = new(0.28f, 0.29f, 0.37f, 0.85f);
    [SerializeField] private Color unaffordableTextColor = new(0.76f, 0.44f, 0.44f, 1f);
    [SerializeField] private Color activeButtonColor = new(0.66f, 0.5f, 0.24f, 1f);
    [SerializeField] private Color disabledButtonColor = new(0.18f, 0.19f, 0.25f, 0.95f);

    private string displayedNodeId;

    public event Action<string> OnUpgradeRequested;

    private void OnEnable()
    {
        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(HandleUpgradeClicked);
    }

    private void OnDisable()
    {
        if (upgradeButton != null)
            upgradeButton.onClick.RemoveListener(HandleUpgradeClicked);
    }

    public void SetBalance(int balance, CurrencyType currency)
    {
        if (balanceText == null) return;

        var label = currency == CurrencyType.PureLight ? "Свет" : "Янтарь";
        balanceText.text = $"{label}: {balance}";
    }

    public void ShowEmpty()
    {
        displayedNodeId = null;

        if (contentRoot != null)
            contentRoot.SetActive(false);

        if (emptyStateRoot != null)
            emptyStateRoot.SetActive(true);
    }

    public void ShowNode(
        UpgradeNodeSO node,
        NodeState state,
        int currentLevel,
        int nextCost,
        CurrencyType currency,
        bool canAfford,
        Color branchColor)
    {
        if (node == null)
        {
            ShowEmpty();
            return;
        }

        displayedNodeId = node.Id;

        if (contentRoot != null)
            contentRoot.SetActive(true);

        if (emptyStateRoot != null)
            emptyStateRoot.SetActive(false);

        if (iconImage != null)
        {
            var hasIcon = node.Icon != null;
            iconImage.gameObject.SetActive(hasIcon);
            iconImage.sprite = hasIcon ? node.Icon : null;
            iconImage.preserveAspect = true;
        }

        if (branchAccentImage != null)
            branchAccentImage.color = dividerColor;

        if (branchText != null)
        {
            branchText.text = UpgradeBranchUtility.GetDisplayName(node.Branch).ToUpperInvariant();
            branchText.color = mutedTextColor;
        }

        if (titleText != null)
        {
            titleText.text = node.Title;
            titleText.color = primaryTextColor;
        }

        if (keystoneTag != null)
            keystoneTag.SetActive(node.IsKeystone);

        if (levelText != null)
        {
            levelText.text = state == NodeState.Maxed
                ? $"Уровень {node.MaxLevel} / {node.MaxLevel} • Максимум"
                : $"Уровень {currentLevel} / {node.MaxLevel}";
            levelText.color = state == NodeState.Maxed ? accentTextColor : mutedTextColor;
        }

        if (descriptionText != null)
        {
            var hasDesc = !string.IsNullOrWhiteSpace(node.Description);
            descriptionText.gameObject.SetActive(hasDesc);
            descriptionText.text = node.Description;
        }

        if (effectsText != null)
        {
            effectsText.text = node.FormatEffects(currentLevel, includeNextLevelPreview: true);
            effectsText.color = accentTextColor;
        }

        var canBuy = state == NodeState.Available && canAfford;

        if (costText != null)
        {
            var showCost = state != NodeState.Maxed;
            costText.gameObject.SetActive(showCost);
            if (showCost)
            {
                costText.text = $"{nextCost} {UpgradeBranchUtility.GetCurrencyShortName(currency)}";
                costText.color = state == NodeState.Available && !canAfford
                    ? unaffordableTextColor
                    : primaryTextColor;
            }
        }

        if (statusText != null)
        {
            string statusMessage = null;
            if (state == NodeState.Locked)
                statusMessage = "Откройте предыдущий узел";
            else if (state == NodeState.Available && !canAfford)
                statusMessage = "Недостаточно ресурсов";

            var showStatus = !string.IsNullOrEmpty(statusMessage);
            statusText.gameObject.SetActive(showStatus);
            if (showStatus)
            {
                statusText.text = statusMessage;
                statusText.color = state == NodeState.Locked ? mutedTextColor : unaffordableTextColor;
            }
        }

        if (upgradeButton != null)
            upgradeButton.interactable = canBuy;

        if (upgradeButtonImage != null)
            upgradeButtonImage.color = canBuy ? activeButtonColor : disabledButtonColor;

        if (upgradeButtonLabel != null)
        {
            upgradeButtonLabel.text = state switch
            {
                NodeState.Maxed => "Изучено",
                NodeState.Locked => "Закрыто",
                _ => currentLevel > 0 ? "Улучшить" : "Открыть"
            };
            upgradeButtonLabel.color = canBuy ? primaryTextColor : mutedTextColor;
        }
    }

    private void HandleUpgradeClicked()
    {
        if (!string.IsNullOrEmpty(displayedNodeId))
            OnUpgradeRequested?.Invoke(displayedNodeId);
    }
}