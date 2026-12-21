using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class HotbarSlotUI : MonoBehaviour, IPointerDownHandler
{
    [Header("Компоненты слота")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text keyLabelText;
    [SerializeField] private TMP_Text countText;

    [Header("Визуал")]
    [Range(0.2f, 1f)]
    [SerializeField] private float emptyStockAlpha = 0.4f;

    public int SlotIndex { get; private set; }
    public RectTransform RectTransform => rectTransform;

    public event Action<int> OnLeftClicked;
    public event Action<int> OnRightClicked;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Setup(int slotIndex, string keyLabel)
    {
        SlotIndex = slotIndex;

        if (keyLabelText != null)
            keyLabelText.text = keyLabel;

        Refresh(null, 0);
    }

    public void Refresh(ItemSO itemData, int count)
    {
        var hasItem = itemData != null;

        if (iconImage != null)
        {
            iconImage.enabled = hasItem && itemData.Icon != null;
            iconImage.sprite = hasItem ? itemData.Icon : null;
            iconImage.preserveAspect = true;
            iconImage.color = hasItem && count <= 0
                ? new Color(1f, 1f, 1f, emptyStockAlpha)
                : Color.white;
        }

        if (countText != null)
        {
            countText.gameObject.SetActive(hasItem);
            if (hasItem)
                countText.text = count.ToString();
        }

        if (canvasGroup != null)
            canvasGroup.alpha = !hasItem || count > 0 ? 1f : 0.75f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            OnLeftClicked?.Invoke(SlotIndex);
        else if (eventData.button == PointerEventData.InputButton.Right)
            OnRightClicked?.Invoke(SlotIndex);
    }
}