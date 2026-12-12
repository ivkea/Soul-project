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

    [Header("Перетаскивание")]
    [SerializeField] private RectTransform dragLayer;
    [SerializeField] private ModuleDragGhostUI dragGhost;

    private readonly Dictionary<OpticalModuleSO, ModuleCardUI> cards = new();
    private ModuleCardUI activeDragCard;

    private void OnEnable()
    {
        if (dragGhost != null)
            dragGhost.End();

        SyncAllCards();

        if (inventory != null)
            inventory.OnModuleCountChanged += HandleModuleCountChanged;

        if (boardController != null)
            boardController.OnModuleRemovedFromBoard += HandleModuleRemovedFromBoard;
    }

    private void OnDisable()
    {
        CancelActiveDrag();

        if (inventory != null)
            inventory.OnModuleCountChanged -= HandleModuleCountChanged;

        if (boardController != null)
            boardController.OnModuleRemovedFromBoard -= HandleModuleRemovedFromBoard;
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

    private void HandleModuleRemovedFromBoard(OpticalModuleSO moduleData)
    {
        if (inventory != null && moduleData != null)
            inventory.Return(moduleData);
    }

    private void HandleCardBeginDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (dragGhost == null || dragLayer == null) return;

        activeDragCard = card;
        dragGhost.Begin(card.ModuleData, dragLayer, eventData);
    }

    private void HandleCardDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (activeDragCard != card || dragGhost == null) return;
        dragGhost.UpdatePosition(eventData);
    }

    private void HandleCardEndDrag(ModuleCardUI card, PointerEventData eventData)
    {
        if (activeDragCard != card) return;

        var rotationStep = dragGhost != null ? dragGhost.RotationStep : 0;
        CancelActiveDrag();

        if (inventory == null || boardController == null) return;
        if (!TryGetCellUnderPointer(eventData, out var targetCell) || !targetCell.CanPlaceModule) return;

        var moduleData = card.ModuleData;
        if (!inventory.TryConsume(moduleData)) return;

        var spawned = boardController.SpawnModuleOnCell(moduleData, targetCell, rotationStep);
        if (spawned == null)
            inventory.Return(moduleData);
    }

    private void HandleCardDragCancelled(ModuleCardUI card)
    {
        if (activeDragCard == card)
            CancelActiveDrag();
    }

    private void CancelActiveDrag()
    {
        activeDragCard = null;

        if (dragGhost != null)
            dragGhost.End();
    }

    private static bool TryGetCellUnderPointer(PointerEventData eventData, out HexCellUI cell)
    {
        var hovered = eventData.pointerCurrentRaycast.gameObject;
        if (hovered != null && hovered.TryGetComponent(out cell))
            return true;

        cell = null;
        return false;
    }
}