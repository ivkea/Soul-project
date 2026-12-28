using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopSellZoneUI : MonoBehaviour, IInventoryDropTarget, IPointerDownHandler
{
    [Header("Ссылки")]
    [SerializeField] private RectTransform zoneRect;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private InventoryDragController dragController;

    private void Reset()
    {
        zoneRect = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        if (dragController != null)
            dragController.RegisterExternalDropTarget(this);

        RefreshHint();
    }

    private void OnDisable()
    {
        if (dragController != null)
            dragController.UnregisterExternalDropTarget(this);
    }

    public InventoryDropResult TryHandleDrop(InventoryItemInstance item, Vector2 screenPosition, Camera eventCamera)
    {
        if (zoneRect == null || shopManager == null || item == null)
            return InventoryDropResult.NotHandled;

        if (!RectTransformUtility.RectangleContainsScreenPoint(zoneRect, screenPosition, eventCamera))
            return InventoryDropResult.NotHandled;

        return shopManager.TrySellItemInstance(item)
            ? InventoryDropResult.HandledConsumeItem
            : InventoryDropResult.NotHandled;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (dragController == null || !dragController.IsHoldingItem || shopManager == null) return;

        var held = dragController.HeldItem;
        if (held == null || !shopManager.CanSellItem(held.ItemData)) return;

        if (shopManager.TrySellItemInstance(held))
            dragController.ConsumeHeldItem();
    }

    public void RefreshHint()
    {
        if (hintText != null)
            hintText.text = "Перетащите янтарь сюда или Shift+ЛКМ для продажи";
    }
}