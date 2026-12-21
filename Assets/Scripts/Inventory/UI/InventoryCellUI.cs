using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class InventoryCellUI : MonoBehaviour
{
    [Header("Компоненты клетки")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image highlightImage;

    [Header("Цвета состояний")]
    [SerializeField] private Color normalColor = new(0.18f, 0.2f, 0.24f, 0.92f);
    [SerializeField] private Color hoverHighlightColor = new(1f, 1f, 1f, 0.14f);
    [SerializeField] private Color validHighlightColor = new(0.25f, 0.85f, 0.45f, 0.45f);
    [SerializeField] private Color invalidHighlightColor = new(0.92f, 0.26f, 0.26f, 0.48f);
    [SerializeField] private Color stackHighlightColor = new(0.95f, 0.78f, 0.22f, 0.48f);
    [SerializeField] private Color swapHighlightColor = new(0.32f, 0.72f, 1f, 0.48f);

    public Vector2Int Coords { get; private set; }

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        backgroundImage = GetComponent<Image>();

        if (backgroundImage != null)
            backgroundImage.raycastTarget = false;
    }

    public void Setup(Vector2Int coords, Vector2 topLeftPosition, float size)
    {
        Coords = coords;

        if (rectTransform != null)
        {
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(0f, 1f);
            rectTransform.pivot = new Vector2(0f, 1f);
            rectTransform.anchoredPosition = topLeftPosition;
            rectTransform.sizeDelta = new Vector2(size, size);
            rectTransform.localScale = Vector3.one;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = normalColor;
            backgroundImage.raycastTarget = false;
        }

        if (highlightImage != null)
            highlightImage.raycastTarget = false;

        SetState(InventoryCellState.Normal);
    }

    public void SetState(InventoryCellState state)
    {
        if (highlightImage == null) return;

        if (state == InventoryCellState.Normal)
        {
            highlightImage.enabled = false;
            return;
        }

        highlightImage.enabled = true;
        highlightImage.color = state switch
        {
            InventoryCellState.Hover => hoverHighlightColor,
            InventoryCellState.Valid => validHighlightColor,
            InventoryCellState.Invalid => invalidHighlightColor,
            InventoryCellState.CanStack => stackHighlightColor,
            InventoryCellState.CanSwap => swapHighlightColor,
            _ => hoverHighlightColor
        };
    }
}