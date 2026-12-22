using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class InventoryGridView : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerMoveHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Компоненты сетки")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private LayoutElement layoutElement;
    [SerializeField] private RectTransform gridAreaRect;
    [SerializeField] private RectTransform cellsContainer;
    [SerializeField] private RectTransform itemsContainer;
    [SerializeField] private TMP_Text titleText;

    [Header("Префабы")]
    [SerializeField] private InventoryCellUI cellPrefab;
    [SerializeField] private InventoryItemUI itemPrefab;

    [Header("Геометрия")]
    [Min(16f)]
    [SerializeField] private float cellSize = 48f;
    [Min(0f)]
    [SerializeField] private float cellSpacing = 3f;
    [SerializeField] private Vector2 panelPadding = new(16f, 16f);
    [Min(0f)]
    [SerializeField] private float headerExtraHeight = 22f;

    private readonly List<InventoryCellUI> cellPool = new();
    private readonly List<InventoryItemUI> itemPool = new();
    private InventoryCellUI[,] spawnedCells;

    private InventoryGrid boundGrid;
    private int lastBuiltLayoutVersion = -1;
    private bool metricsDirty = true;
    private bool isSubscribed;

    public InventoryGrid Grid => boundGrid;
    public float CellSize => cellSize;
    public float CellSpacing => cellSpacing;
    public RectTransform GridAreaRect => gridAreaRect != null ? gridAreaRect : cellsContainer;

    public event Action<InventoryGridView, PointerEventData> OnPointerEnteredGrid;
    public event Action<InventoryGridView> OnPointerExitedGrid;
    public event Action<InventoryGridView, PointerEventData> OnPointerMovedInGrid;
    public event Action<InventoryGridView, PointerEventData> OnPointerDownInGrid;
    public event Action<InventoryGridView, PointerEventData> OnPointerUpInGrid;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        layoutElement = GetComponent<LayoutElement>();
    }

    private void OnEnable()
    {
        if (boundGrid == null) return;

        SubscribeToGrid();
        SyncLayoutIfNeeded();
        RefreshItems();
    }

    private void OnDisable()
    {
        UnsubscribeFromGrid();
        ClearAllHighlights();
    }

    public void OnPointerEnter(PointerEventData eventData) => OnPointerEnteredGrid?.Invoke(this, eventData);

    public void OnPointerExit(PointerEventData eventData) => OnPointerExitedGrid?.Invoke(this);

    public void OnPointerMove(PointerEventData eventData) => OnPointerMovedInGrid?.Invoke(this, eventData);

    public void OnPointerDown(PointerEventData eventData) => OnPointerDownInGrid?.Invoke(this, eventData);

    public void OnPointerUp(PointerEventData eventData) => OnPointerUpInGrid?.Invoke(this, eventData);

    public void ConfigureCellMetrics(float newCellSize, float newCellSpacing)
    {
        var clampedSize = Mathf.Max(16f, newCellSize);
        var clampedSpacing = Mathf.Max(0f, newCellSpacing);

        if (Mathf.Approximately(cellSize, clampedSize) && Mathf.Approximately(cellSpacing, clampedSpacing))
            return;

        cellSize = clampedSize;
        cellSpacing = clampedSpacing;
        metricsDirty = true;

        if (boundGrid != null && isActiveAndEnabled)
        {
            SyncLayoutIfNeeded();
            RefreshItems();
        }
    }

    public void Bind(InventoryGrid grid)
    {
        if (ReferenceEquals(boundGrid, grid))
        {
            if (isActiveAndEnabled && boundGrid != null)
            {
                SubscribeToGrid();
                SyncLayoutIfNeeded();
                RefreshItems();
            }

            return;
        }

        UnsubscribeFromGrid();
        boundGrid = grid;
        lastBuiltLayoutVersion = -1;

        if (boundGrid == null)
        {
            DeactivatePooledItems();
            DeactivatePooledCells();
            return;
        }

        if (isActiveAndEnabled)
        {
            SubscribeToGrid();
            SyncLayoutIfNeeded();
            RefreshItems();
        }
    }

    public void Unbind()
    {
        UnsubscribeFromGrid();
        boundGrid = null;
        lastBuiltLayoutVersion = -1;
        DeactivatePooledItems();
        DeactivatePooledCells();
    }

    public bool TryScreenPointToCell(Vector2 screenPosition, Camera eventCamera, out Vector2Int cell)
    {
        cell = Vector2Int.zero;
        var area = GridAreaRect;
        if (boundGrid == null || area == null) return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                area, screenPosition, eventCamera, out var localPoint))
        {
            return false;
        }

        var rect = area.rect;
        var fromLeft = localPoint.x - rect.xMin;
        var fromTop = rect.yMax - localPoint.y;

        if (fromLeft < 0f || fromTop < 0f || fromLeft > rect.width || fromTop > rect.height)
            return false;

        var step = cellSize + cellSpacing;
        var x = Mathf.Clamp(Mathf.FloorToInt(fromLeft / step), 0, boundGrid.Width - 1);
        var y = Mathf.Clamp(Mathf.FloorToInt(fromTop / step), 0, boundGrid.Height - 1);

        cell = new Vector2Int(x, y);
        return true;
    }

    public void SetCellState(Vector2Int coords, InventoryCellState state)
    {
        if (spawnedCells == null) return;
        if (coords.x < 0 || coords.x >= spawnedCells.GetLength(0)
            || coords.y < 0 || coords.y >= spawnedCells.GetLength(1))
        {
            return;
        }

        var cellUI = spawnedCells[coords.x, coords.y];
        if (cellUI != null)
            cellUI.SetState(state);
    }

    public void ClearAllHighlights()
    {
        if (spawnedCells == null) return;

        var w = spawnedCells.GetLength(0);
        var h = spawnedCells.GetLength(1);

        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                if (spawnedCells[x, y] != null)
                    spawnedCells[x, y].SetState(InventoryCellState.Normal);
            }
        }
    }

    private void SubscribeToGrid()
    {
        if (isSubscribed || boundGrid == null) return;

        boundGrid.OnLayoutChanged += HandleLayoutChanged;
        boundGrid.OnGridChanged += HandleGridChanged;
        isSubscribed = true;
    }

    private void UnsubscribeFromGrid()
    {
        if (!isSubscribed) return;

        if (boundGrid != null)
        {
            boundGrid.OnLayoutChanged -= HandleLayoutChanged;
            boundGrid.OnGridChanged -= HandleGridChanged;
        }

        isSubscribed = false;
    }

    private void HandleLayoutChanged(InventoryGrid _) => SyncLayoutIfNeeded();

    private void HandleGridChanged(InventoryGrid _) => RefreshItems();

    private void SyncLayoutIfNeeded()
    {
        if (boundGrid == null) return;
        if (!metricsDirty && lastBuiltLayoutVersion == boundGrid.LayoutVersion) return;

        if (titleText != null)
            titleText.text = boundGrid.DisplayName;

        UpdateSizes();
        RebuildCellsFromPool();

        metricsDirty = false;
        lastBuiltLayoutVersion = boundGrid.LayoutVersion;
    }

    private void UpdateSizes()
    {
        var gridWidth = boundGrid.Width * cellSize + Mathf.Max(0, boundGrid.Width - 1) * cellSpacing;
        var gridHeight = boundGrid.Height * cellSize + Mathf.Max(0, boundGrid.Height - 1) * cellSpacing;

        if (gridAreaRect != null)
            gridAreaRect.sizeDelta = new Vector2(gridWidth, gridHeight);

        var totalWidth = gridWidth + panelPadding.x;
        var totalHeight = gridHeight + panelPadding.y + (titleText != null ? headerExtraHeight : 0f);

        if (rectTransform != null)
            rectTransform.sizeDelta = new Vector2(totalWidth, totalHeight);

        if (layoutElement != null)
        {
            layoutElement.preferredWidth = totalWidth;
            layoutElement.preferredHeight = totalHeight;
            layoutElement.minWidth = totalWidth;
            layoutElement.minHeight = totalHeight;
        }
    }

    private void RebuildCellsFromPool()
    {
        if (cellPrefab == null || cellsContainer == null || boundGrid == null)
        {
            DeactivatePooledCells();
            return;
        }

        spawnedCells = new InventoryCellUI[boundGrid.Width, boundGrid.Height];
        var step = cellSize + cellSpacing;
        var usedCount = 0;

        for (var y = 0; y < boundGrid.Height; y++)
        {
            for (var x = 0; x < boundGrid.Width; x++)
            {
                if (!boundGrid.IsCellActive(x, y)) continue;

                var cellUI = GetOrCreateCell(usedCount++);
                cellUI.gameObject.SetActive(true);
                cellUI.Setup(new Vector2Int(x, y), new Vector2(x * step, -y * step), cellSize);
                spawnedCells[x, y] = cellUI;
            }
        }

        for (var i = usedCount; i < cellPool.Count; i++)
        {
            if (cellPool[i] != null && cellPool[i].gameObject.activeSelf)
                cellPool[i].gameObject.SetActive(false);
        }
    }

    private void RefreshItems()
    {
        if (itemPrefab == null || itemsContainer == null || boundGrid == null)
        {
            DeactivatePooledItems();
            return;
        }

        var gridItems = boundGrid.Items;
        var usedCount = 0;

        for (var i = 0; i < gridItems.Count; i++)
        {
            var instance = gridItems[i];
            if (instance == null || instance.ItemData == null) continue;

            var itemUI = GetOrCreateItem(usedCount++);
            itemUI.gameObject.SetActive(true);
            itemUI.Setup(instance, cellSize, cellSpacing);
        }

        for (var i = usedCount; i < itemPool.Count; i++)
        {
            if (itemPool[i] != null && itemPool[i].gameObject.activeSelf)
                itemPool[i].gameObject.SetActive(false);
        }
    }

    private InventoryCellUI GetOrCreateCell(int index)
    {
        while (cellPool.Count <= index)
        {
            var created = Instantiate(cellPrefab, cellsContainer);
            created.name = $"Cell_{cellPool.Count}";
            cellPool.Add(created);
        }

        return cellPool[index];
    }

    private InventoryItemUI GetOrCreateItem(int index)
    {
        while (itemPool.Count <= index)
        {
            var created = Instantiate(itemPrefab, itemsContainer);
            created.name = $"Item_{itemPool.Count}";
            itemPool.Add(created);
        }

        return itemPool[index];
    }

    private void DeactivatePooledCells()
    {
        for (var i = 0; i < cellPool.Count; i++)
        {
            if (cellPool[i] != null && cellPool[i].gameObject.activeSelf)
                cellPool[i].gameObject.SetActive(false);
        }

        spawnedCells = null;
    }

    private void DeactivatePooledItems()
    {
        for (var i = 0; i < itemPool.Count; i++)
        {
            if (itemPool[i] != null && itemPool[i].gameObject.activeSelf)
                itemPool[i].gameObject.SetActive(false);
        }
    }
}