using UnityEngine;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup), typeof(InventoryItemUI))]
public class InventoryDragGhostUI : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private InventoryItemUI itemVisual;

    [Header("Визуал")]
    [Range(0.25f, 1f)]
    [SerializeField] private float dragAlpha = 0.85f;

    private float currentCellSize = 48f;
    private float currentCellSpacing = 3f;
    private Vector2Int currentGrabOffset;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        itemVisual = GetComponent<InventoryItemUI>();
    }

    private void Awake()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (itemVisual == null) itemVisual = GetComponent<InventoryItemUI>();

        Hide();
    }

    public void Show(
        ItemSO itemData,
        int rotationSteps,
        int stackCount,
        Vector2Int grabOffset,
        float cellSize,
        float cellSpacing)
    {
        currentCellSize = cellSize;
        currentCellSpacing = cellSpacing;
        currentGrabOffset = grabOffset;

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        if (rectTransform != null)
        {
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0f, 1f);
        }

        if (itemVisual != null)
            itemVisual.SetupPreview(itemData, rotationSteps, stackCount, cellSize, cellSpacing);

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = dragAlpha;
        }
    }

    public void UpdatePosition(RectTransform dragLayer, Vector2 screenPosition, Camera eventCamera)
    {
        if (dragLayer == null || rectTransform == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragLayer, screenPosition, eventCamera, out var localCursor))
        {
            return;
        }

        var step = currentCellSize + currentCellSpacing;
        var offsetX = currentGrabOffset.x * step + currentCellSize * 0.5f;
        var offsetY = currentGrabOffset.y * step + currentCellSize * 0.5f;

        rectTransform.localPosition = new Vector3(
            localCursor.x - offsetX,
            localCursor.y + offsetY,
            0f);
    }

    public void Hide()
    {
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }
}