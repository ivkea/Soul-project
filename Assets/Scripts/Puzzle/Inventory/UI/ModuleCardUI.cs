using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class ModuleCardUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Компоненты")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text countText;

    [Header("Состояние при пустом стеке (x0)")]
    [Range(0.15f, 0.9f)]
    [SerializeField] private float emptyAlpha = 0.4f;
    [SerializeField] private Color availableCountColor = Color.white;
    [SerializeField] private Color emptyCountColor = new(0.65f, 0.65f, 0.65f, 1f);

    private int currentCount;
    private bool isDragging;

    public OpticalModuleSO ModuleData { get; private set; }

    public event Action<ModuleCardUI, PointerEventData> OnCardBeginDrag;
    public event Action<ModuleCardUI, PointerEventData> OnCardDrag;
    public event Action<ModuleCardUI, PointerEventData> OnCardEndDrag;
    public event Action<ModuleCardUI> OnCardDragCancelled;

    private void Reset()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        if (!isDragging) return;

        isDragging = false;
        OnCardDragCancelled?.Invoke(this);
    }

    public void Setup(OpticalModuleSO moduleData, int count)
    {
        ModuleData = moduleData;

        if (nameText != null && moduleData != null)
            nameText.text = moduleData.DisplayName;

        if (iconImage != null)
        {
            var hasIcon = moduleData != null && moduleData.Icon != null;
            iconImage.enabled = hasIcon;
            iconImage.sprite = hasIcon ? moduleData.Icon : null;
            iconImage.preserveAspect = true;
        }

        SetCount(count);
    }

    public void SetCount(int count)
    {
        currentCount = Mathf.Max(0, count);
        var hasStock = currentCount > 0;

        if (countText != null)
        {
            countText.text = $"x{currentCount}";
            countText.color = hasStock ? availableCountColor : emptyCountColor;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = hasStock ? 1f : emptyAlpha;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (ModuleData == null || currentCount <= 0) return;

        isDragging = true;
        OnCardBeginDrag?.Invoke(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        OnCardDrag?.Invoke(this, eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        isDragging = false;
        OnCardEndDrag?.Invoke(this, eventData);
    }
}