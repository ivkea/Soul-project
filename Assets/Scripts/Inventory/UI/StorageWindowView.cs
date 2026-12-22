using UnityEngine;
using UnityEngine.UI;

public class StorageWindowView : MonoBehaviour
{
    [Header("Контейнеры данных")]
    [SerializeField] private InventoryContainer storageContainer;
    [SerializeField] private string storageCompartmentId = InventoryCompartmentIds.Storage;
    [SerializeField] private InventoryContainer playerBackpack;

    [Header("UI и контроллер")]
    [SerializeField] private InventoryGridView storageGridView;
    [SerializeField] private BackpackView embeddedBackpackView;
    [SerializeField] private InventoryDragController dragController;
    [SerializeField] private RectTransform layoutRootToRebuild;

    [Header("Единый размер клеток для Сундука")]
    [SerializeField] private bool overrideCellMetrics = true;
    [Min(16f)]
    [SerializeField] private float cellSize = 48f;
    [Min(0f)]
    [SerializeField] private float cellSpacing = 3f;

    private void OnEnable()
    {
        BindStorage();

        if (embeddedBackpackView != null && playerBackpack != null)
            embeddedBackpackView.SetContainer(playerBackpack);

        var root = layoutRootToRebuild != null ? layoutRootToRebuild : transform as RectTransform;
        if (root != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
    }

    private void OnDisable()
    {
        if (dragController != null && storageGridView != null)
            dragController.UnregisterGridView(storageGridView);
    }

    private void BindStorage()
    {
        if (storageContainer == null || storageGridView == null) return;

        storageContainer.EnsureInitialized();

        if (overrideCellMetrics)
            storageGridView.ConfigureCellMetrics(cellSize, cellSpacing);

        if (storageContainer.TryGetGrid(storageCompartmentId, out var grid))
        {
            storageGridView.Bind(grid);
            if (!storageGridView.gameObject.activeSelf)
                storageGridView.gameObject.SetActive(true);

            if (dragController != null)
                dragController.RegisterGridView(storageGridView, storageContainer);
        }
    }
}