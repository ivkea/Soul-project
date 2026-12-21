using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class InventoryItemUI : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform tilesContainer;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text stackText;

    [Header("Визуал формы")]
    [SerializeField] private Sprite tileSprite;
    [SerializeField] private Color tileColor = new(0.28f, 0.36f, 0.44f, 0.92f);
    [Min(0f)]
    [SerializeField] private float iconPadding = 5f;
    [Min(0f)]
    [SerializeField] private float tileInset = 1f;

    private readonly List<Image> tilePool = new();
    private readonly List<Vector2Int> shapeCellsBuffer = new(16);
    private readonly List<Vector2Int> boundsBuffer = new(16);

    public InventoryItemInstance ItemInstance { get; private set; }

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Setup(InventoryItemInstance instance, float cellSize, float cellSpacing)
    {
        ItemInstance = instance;
        if (instance == null || instance.ItemData == null) return;

        ApplyVisual(
            instance.ItemData,
            instance.RotationSteps,
            instance.StackCount,
            instance.Origin,
            cellSize,
            cellSpacing,
            applyGridPosition: true);

        SetDimmed(false);
    }

    public void SetupPreview(
        ItemSO itemData,
        int rotationSteps,
        int stackCount,
        float cellSize,
        float cellSpacing)
    {
        ItemInstance = null;
        if (itemData == null) return;

        ApplyVisual(
            itemData,
            rotationSteps,
            stackCount,
            Vector2Int.zero,
            cellSize,
            cellSpacing,
            applyGridPosition: false);
    }

    public void SetDimmed(bool dimmed, float dimmedAlpha = 0.35f)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = dimmed ? dimmedAlpha : 1f;
    }

    private void ApplyVisual(
        ItemSO itemData,
        int rotationSteps,
        int stackCount,
        Vector2Int origin,
        float cellSize,
        float cellSpacing,
        bool applyGridPosition)
    {
        var step = cellSize + cellSpacing;
        var normalizedRot = itemData.CanRotate ? InventoryShapeUtility.NormalizeRotation(rotationSteps) : 0;

        InventoryShapeUtility.GetNormalizedCells(itemData, normalizedRot, shapeCellsBuffer);
        var rotatedBounds = GetBoundsFromCells(shapeCellsBuffer);
        var unrotatedBounds = InventoryShapeUtility.GetRotatedBounds(itemData, 0, boundsBuffer);

        var rootWidth = rotatedBounds.x * cellSize + Mathf.Max(0, rotatedBounds.x - 1) * cellSpacing;
        var rootHeight = rotatedBounds.y * cellSize + Mathf.Max(0, rotatedBounds.y - 1) * cellSpacing;

        if (rectTransform != null)
        {
            if (applyGridPosition)
            {
                rectTransform.anchorMin = new Vector2(0f, 1f);
                rectTransform.anchorMax = new Vector2(0f, 1f);
                rectTransform.pivot = new Vector2(0f, 1f);
                rectTransform.anchoredPosition = new Vector2(origin.x * step, -origin.y * step);
            }

            rectTransform.sizeDelta = new Vector2(rootWidth, rootHeight);
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.localScale = Vector3.one;
        }

        if (canvasGroup != null)
            canvasGroup.blocksRaycasts = false;

        RebuildShapeTiles(cellSize, step);
        UpdateIcon(itemData, normalizedRot, unrotatedBounds, cellSize, cellSpacing);
        UpdateStackLabel(stackCount, cellSize, step);
    }

    private void RebuildShapeTiles(float cellSize, float step)
    {
        if (tilesContainer == null) return;

        EnsureTilePool(shapeCellsBuffer.Count);

        var tileSize = Mathf.Max(2f, cellSize - tileInset * 2f);

        for (var i = 0; i < tilePool.Count; i++)
        {
            var tile = tilePool[i];
            if (i < shapeCellsBuffer.Count)
            {
                var cell = shapeCellsBuffer[i];
                tile.gameObject.SetActive(true);
                tile.sprite = tileSprite;
                tile.color = tileColor;
                tile.raycastTarget = false;

                var rt = tile.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(cell.x * step + tileInset, -(cell.y * step + tileInset));
                rt.sizeDelta = new Vector2(tileSize, tileSize);
                rt.localScale = Vector3.one;
            }
            else
            {
                tile.gameObject.SetActive(false);
            }
        }
    }

    private void UpdateIcon(
        ItemSO itemData,
        int normalizedRot,
        Vector2Int unrotatedBounds,
        float cellSize,
        float cellSpacing)
    {
        if (iconImage == null) return;

        var hasIcon = itemData.Icon != null;
        iconImage.enabled = hasIcon;
        iconImage.sprite = hasIcon ? itemData.Icon : null;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        var baseWidth = unrotatedBounds.x * cellSize + Mathf.Max(0, unrotatedBounds.x - 1) * cellSpacing;
        var baseHeight = unrotatedBounds.y * cellSize + Mathf.Max(0, unrotatedBounds.y - 1) * cellSpacing;

        var iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(
            Mathf.Max(4f, baseWidth - iconPadding * 2f),
            Mathf.Max(4f, baseHeight - iconPadding * 2f));
        iconRect.localRotation = Quaternion.Euler(0f, 0f, -normalizedRot * 90f);
        iconRect.localScale = Vector3.one;
    }

    private void UpdateStackLabel(int stackCount, float cellSize, float step)
    {
        if (stackText == null) return;

        var showStack = stackCount > 1;
        stackText.gameObject.SetActive(showStack);
        if (!showStack) return;

        stackText.text = $"x{stackCount}";
        stackText.raycastTarget = false;

        var badgeCell = FindBottomRightMostCell(shapeCellsBuffer);
        var labelRect = stackText.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(0f, 1f);
        labelRect.pivot = new Vector2(1f, 0f);
        labelRect.anchoredPosition = new Vector2(
            badgeCell.x * step + cellSize - 3f,
            -(badgeCell.y * step + cellSize - 2f));
        labelRect.localScale = Vector3.one;
    }

    private void EnsureTilePool(int requiredCount)
    {
        while (tilePool.Count < requiredCount)
        {
            var tileObj = new GameObject($"Tile_{tilePool.Count}", typeof(RectTransform), typeof(Image));
            tileObj.transform.SetParent(tilesContainer, false);

            var img = tileObj.GetComponent<Image>();
            img.raycastTarget = false;
            tilePool.Add(img);
        }
    }

    private static Vector2Int GetBoundsFromCells(List<Vector2Int> cells)
    {
        var maxX = 0;
        var maxY = 0;

        for (var i = 0; i < cells.Count; i++)
        {
            if (cells[i].x > maxX) maxX = cells[i].x;
            if (cells[i].y > maxY) maxY = cells[i].y;
        }

        return new Vector2Int(maxX + 1, maxY + 1);
    }

    private static Vector2Int FindBottomRightMostCell(List<Vector2Int> cells)
    {
        var best = Vector2Int.zero;
        for (var i = 0; i < cells.Count; i++)
        {
            var c = cells[i];
            if (c.y > best.y || (c.y == best.y && c.x > best.x))
                best = c;
        }

        return best;
    }
}