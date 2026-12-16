using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ModuleInventoryView : MonoBehaviour
{
    [Header("Системы")]
    [SerializeField] private ModuleInventory inventory;
    [SerializeField] private OpticalBoardController boardController;

    [Header("UI инвентаря")]
    [SerializeField] private ModuleCardUI cardPrefab;
    [SerializeField] private RectTransform cardsContainer;

    private readonly Dictionary<OpticalModuleSO, ModuleCardUI> cards = new();
    private ModuleCardUI activeDragCard;
    private HexModuleUI activeDraggedModule;

    private void OnEnable()
    {
        SyncAllCards();

        if (inventory != null)
            inventory.OnModuleCountChanged += HandleModuleCountChanged;
    }

    private void OnDisable()
    {
        CancelActiveDrag();

        if (inventory != null)
            inventory.OnModuleCountChanged -= HandleModuleCountChanged;
    }

    private void OnDestroy()
    {
        foreach (var pair in cards)
        {
            if (pair.Value == null) continue;
            UnsubscribeCard(pair.Value);
        }
    }

    private void SyncAllCards()
    {
        if (inventory == null) return;

        var registered = inventory.RegisteredModules;
        for (var i = 0; i < registered.Count; i++)
        {
            var moduleData = registered[i];
            if (moduleData == null) continue;

            var count = inventory.GetCount(moduleData);
            if (cards.TryGetValue(moduleData, out var existingCard))
                existingCard.SetCount(count);
            else
                CreateCard(moduleData, count);
        }
    }

    private void CreateCard(OpticalModuleSO moduleData, int count)
    {
        if (cardPrefab == null || cardsContainer == null || moduleData == null) return;

        var card = Instantiate(cardPrefab, cardsContainer);
        card.name = $"Card_{moduleData.ModuleType}";
        card.Setup(moduleData, count);

        card.OnCardBeginDrag += HandleCardBeginDrag;
        card.OnCardDrag += HandleCardDrag;
        card.OnCardEndDrag += HandleCardEndDrag;
        card.OnCardDragCancelled += HandleCardDragCancelled;

        cards[moduleData] = card;
    }

    private void UnsubscribeCard(ModuleCardUI card)
    {
        card.OnCardBeginDrag -= HandleCardBeginDrag;
        card.OnCardDrag -= HandleCardDrag;
        card.OnCardEndDrag -= HandleCardEndDrag;
        card.OnCardDragCancelled -= HandleCardDragCancelled;
    }

    private void HandleModuleCountChanged(OpticalModuleSO moduleData, int newCount)
    {
        if (moduleData == null) return;

        if (cards.TryGetValue(moduleData, out var card))
            card.SetCount(newCount);
        else
            CreateCard(moduleData, newCount);
    }

    private void HandleCardBeginDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (boardController == null) return;

        CancelActiveDrag();
        activeDragCard = card;
        activeDraggedModule = boardController.BeginDragFromInventory(card.ModuleData, eventData);
    }

    private void HandleCardDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (activeDragCard != card || activeDraggedModule == null || boardController == null) return;
        boardController.UpdateDragFromInventory(activeDraggedModule, eventData);
    }

    private void HandleCardEndDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (activeDragCard != card) return;

        var draggedModule = activeDraggedModule;
        activeDragCard = null;
        activeDraggedModule = null;

        if (draggedModule == null) return;

        if (boardController != null)
            boardController.EndDragFromInventory(draggedModule, eventData);
        else
            Destroy(draggedModule.gameObject);
    }

    private void HandleCardDragCancelled(ModuleCardUI card)
    {
        if (activeDragCard == card)
            CancelActiveDrag();
    }

    private void CancelActiveDrag()
    {
        activeDragCard = null;

        if (activeDraggedModule == null) return;

        if (boardController != null)
            boardController.CancelDragFromInventory(activeDraggedModule);
        else
            Destroy(activeDraggedModule.gameObject);

        activeDraggedModule = null;
    }
}