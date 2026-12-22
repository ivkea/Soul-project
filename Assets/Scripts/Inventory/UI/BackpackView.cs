using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BackpackView : MonoBehaviour
{
    private const string MainId = "main";
    private const string LeftPouchId = "left_pouch";
    private const string RightPouchId = "right_pouch";
    private const string SidePouchId = "side_pouch";

    [Header("Источники")]
    [SerializeField] private InventoryContainer backpackContainer;
    [SerializeField] private InventoryDragController dragController;

    [Header("Отделения рюкзака")]
    [SerializeField] private InventoryGridView mainGridView;
    [SerializeField] private InventoryGridView leftPouchView;
    [SerializeField] private InventoryGridView rightPouchView;
    [SerializeField] private InventoryGridView sidePouchView;

    [Header("Единый размер клеток")]
    [SerializeField] private bool overrideCellMetrics = true;
    [Min(16f)]
    [SerializeField] private float cellSize = 48f;
    [Min(0f)]
    [SerializeField] private float cellSpacing = 3f;

    [Header("Опциональный заголовок")]
    [SerializeField] private TMP_Text capacityText;
    [SerializeField] private RectTransform layoutRootToRebuild;

    private readonly List<InventoryGridView> activeGridViews = new(4);

    public InventoryContainer Container => backpackContainer;
    public IReadOnlyList<InventoryGridView> ActiveGridViews => activeGridViews;

    private void OnEnable()
    {
        if (backpackContainer != null)
        {
            backpackContainer.OnLayoutRebuilt += HandleLayoutRebuilt;
            backpackContainer.OnContainerChanged += HandleContainerChanged;
        }

        BindAll();
    }

    private void OnDisable()
    {
        UnregisterAllFromDragController();

        if (backpackContainer != null)
        {
            backpackContainer.OnLayoutRebuilt -= HandleLayoutRebuilt;
            backpackContainer.OnContainerChanged -= HandleContainerChanged;
        }
    }

    public void SetContainer(InventoryContainer container)
    {
        if (isActiveAndEnabled && backpackContainer != null)
        {
            backpackContainer.OnLayoutRebuilt -= HandleLayoutRebuilt;
            backpackContainer.OnContainerChanged -= HandleContainerChanged;
        }

        backpackContainer = container;

        if (isActiveAndEnabled && backpackContainer != null)
        {
            backpackContainer.OnLayoutRebuilt += HandleLayoutRebuilt;
            backpackContainer.OnContainerChanged += HandleContainerChanged;
            BindAll();
        }
    }

    public void BindAll()
    {
        UnregisterAllFromDragController();
        activeGridViews.Clear();

        if (backpackContainer == null) return;

        backpackContainer.EnsureInitialized();

        BindCompartment(mainGridView, MainId);
        BindCompartment(leftPouchView, LeftPouchId);
        BindCompartment(rightPouchView, RightPouchId);
        BindCompartment(sidePouchView, SidePouchId);

        RefreshCapacityHeader();

        var root = layoutRootToRebuild != null ? layoutRootToRebuild : transform as RectTransform;
        if (root != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }

    private void BindCompartment(InventoryGridView view, string compartmentId)
    {
        if (view == null) return;

        if (overrideCellMetrics)
            view.ConfigureCellMetrics(cellSize, cellSpacing);

        if (backpackContainer.TryGetGrid(compartmentId, out var grid) && grid.IsUnlocked)
        {
            view.gameObject.SetActive(true);
            view.Bind(grid);
            activeGridViews.Add(view);

            if (dragController != null)
                dragController.RegisterGridView(view, backpackContainer);
        }
        else
        {
            view.Unbind();
            view.gameObject.SetActive(false);
        }
    }

    private void UnregisterAllFromDragController()
    {
        if (dragController == null) return;

        for (var i = 0; i < activeGridViews.Count; i++)
            dragController.UnregisterGridView(activeGridViews[i]);
    }

    private void RefreshCapacityHeader()
    {
        if (capacityText != null && backpackContainer != null)
            capacityText.text = $"Рюкзак ({backpackContainer.GetTotalUnlockedCells()} кл.)";
    }

    private void HandleLayoutRebuilt(InventoryContainer _) => BindAll();

    private void HandleContainerChanged(InventoryContainer _) => RefreshCapacityHeader();
}