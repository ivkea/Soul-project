using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UpgradeNodeUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI Элементы")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Button button;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image branchAccentImage;
    [SerializeField] private Image selectionFrameImage;
    [SerializeField] private Image iconImage;
    [SerializeField] private GameObject keystoneBadge;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text costText;

    [Header("Спокойная каменная палитра")]
    [SerializeField] private Color lockedBgColor = new(0.11f, 0.12f, 0.16f, 0.96f);
    [SerializeField] private Color availableBgColor = new(0.16f, 0.17f, 0.23f, 0.98f);
    [SerializeField] private Color purchasedBgColor = new(0.19f, 0.2f, 0.26f, 1f);
    [SerializeField] private Color maxedBgColor = new(0.24f, 0.21f, 0.17f, 1f);
    [SerializeField] private Color lockedBorderColor = new(0.22f, 0.23f, 0.3f, 0.9f);
    [SerializeField] private Color availableBorderColor = new(0.42f, 0.44f, 0.54f, 1f);
    [SerializeField] private Color activeAccentColor = new(0.84f, 0.65f, 0.32f, 1f);
    [SerializeField] private Color selectionColor = new(0.93f, 0.9f, 0.84f, 1f);
    [SerializeField] private Color normalTextColor = new(0.93f, 0.9f, 0.84f, 1f);
    [SerializeField] private Color mutedTextColor = new(0.62f, 0.62f, 0.68f, 1f);
    [SerializeField] private Color affordableCostColor = new(0.86f, 0.72f, 0.44f, 1f);
    [SerializeField] private Color unaffordableCostColor = new(0.75f, 0.42f, 0.42f, 1f);

    [Header("Масштаб и прозрачность")]
    [Range(0.2f, 1f)]
    [SerializeField] private float lockedAlpha = 0.6f;
    [Min(1f)]
    [SerializeField] private float keystoneScale = 1.12f;
    [Min(1f)]
    [SerializeField] private float hoverScaleMultiplier = 1.05f;

    private UpgradeNodeSO nodeData;
    private bool isHovered;
    private bool isSelected;

    public string NodeId => nodeData != null ? nodeData.Id : string.Empty;

    public event Action<string> OnNodeClicked;
    public event Action<string> OnNodeHovered;
    public event Action<string> OnNodeUnhovered;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        button = GetComponent<Button>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        isHovered = false;
        ApplyScaleAndSelection();
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(HandleNodeClicked);
    }

    public void Setup(
        UpgradeNodeSO data,
        Color branchAccentColor,
        NodeState initialState,
        int initialLevel,
        int nextCost,
        bool canAfford)
    {
        nodeData = data;
        if (nodeData == null) return;

        if (titleText != null)
            titleText.text = nodeData.Title;

        if (iconImage != null)
        {
            var hasIcon = nodeData.Icon != null;
            iconImage.gameObject.SetActive(hasIcon);
            iconImage.sprite = hasIcon ? nodeData.Icon : null;
            iconImage.preserveAspect = true;
        }

        if (keystoneBadge != null)
            keystoneBadge.SetActive(nodeData.IsKeystone);

        if (button != null)
        {
            button.onClick.RemoveListener(HandleNodeClicked);
            button.onClick.AddListener(HandleNodeClicked);
        }

        Refresh(initialState, initialLevel, nextCost, canAfford);
        ApplyScaleAndSelection();
    }

    public void Refresh(NodeState state, int currentLevel, int nextCost, bool canAfford)
    {
        if (nodeData == null) return;

        var visible = state != NodeState.Hidden;
        if (gameObject.activeSelf != visible)
            gameObject.SetActive(visible);

        if (!visible) return;

        var isPurchased = currentLevel > 0 && state != NodeState.Maxed;

        if (titleText != null)
            titleText.color = state == NodeState.Locked ? mutedTextColor : normalTextColor;

        if (levelText != null)
        {
            levelText.text = state == NodeState.Maxed ? "MAX" : $"{currentLevel}/{nodeData.MaxLevel}";
            levelText.color = state == NodeState.Maxed ? activeAccentColor : mutedTextColor;
        }

        if (costText != null)
        {
            var showCost = state != NodeState.Maxed;
            if (costText.gameObject.activeSelf != showCost)
                costText.gameObject.SetActive(showCost);

            if (showCost)
            {
                costText.text = nextCost.ToString();
                costText.color = state == NodeState.Available && !canAfford
                    ? unaffordableCostColor
                    : affordableCostColor;
            }
        }

        if (button != null)
            button.interactable = true;

        if (backgroundImage != null)
        {
            backgroundImage.color = state switch
            {
                NodeState.Locked => lockedBgColor,
                NodeState.Maxed => maxedBgColor,
                _ => isPurchased ? purchasedBgColor : availableBgColor
            };
        }

        if (branchAccentImage != null)
        {
            if (state == NodeState.Maxed || isPurchased)
                branchAccentImage.color = activeAccentColor;
            else if (state == NodeState.Available)
                branchAccentImage.color = canAfford ? Color.Lerp(availableBorderColor, activeAccentColor, 0.45f) : availableBorderColor;
            else
                branchAccentImage.color = lockedBorderColor;
        }

        if (iconImage != null && iconImage.gameObject.activeSelf)
        {
            iconImage.color = state == NodeState.Locked
                ? new Color(0.65f, 0.65f, 0.7f, 0.65f)
                : normalTextColor;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = state == NodeState.Locked ? lockedAlpha : 1f;
    }

    public void SetSelected(bool selected)
    {
        if (isSelected == selected) return;

        isSelected = selected;
        ApplyScaleAndSelection();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        ApplyScaleAndSelection();

        if (nodeData != null)
            OnNodeHovered?.Invoke(nodeData.Id);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        ApplyScaleAndSelection();

        if (nodeData != null)
            OnNodeUnhovered?.Invoke(nodeData.Id);
    }

    private void HandleNodeClicked()
    {
        if (nodeData != null)
            OnNodeClicked?.Invoke(nodeData.Id);
    }

    private void ApplyScaleAndSelection()
    {
        var baseScale = nodeData != null && nodeData.IsKeystone ? keystoneScale : 1f;
        var finalScale = isHovered ? baseScale * hoverScaleMultiplier : baseScale;

        if (rectTransform != null)
            rectTransform.localScale = Vector3.one * finalScale;
        else
            transform.localScale = Vector3.one * finalScale;

        if (selectionFrameImage != null)
        {
            var showFrame = isSelected || isHovered;
            selectionFrameImage.enabled = showFrame;
            if (showFrame)
            {
                var frameColor = selectionColor;
                frameColor.a = isSelected ? 0.95f : 0.45f;
                selectionFrameImage.color = frameColor;
            }
        }
    }
}