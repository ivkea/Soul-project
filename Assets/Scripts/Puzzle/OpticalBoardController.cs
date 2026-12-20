using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class OpticalBoardController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private RectTransform dragLayer;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;

    private readonly HashSet<HexModuleUI> boundModules = new();

    private HexModuleUI hoveredModule;
    private HexModuleUI activeDraggingModule;
    private HexModuleUI pendingRestoreModule;
    private bool isDraggingFromInventory;

    private void OnEnable()
    {
        SubscribeRotationInput();

        if (boardManager != null)
        {
            boardManager.OnBeforeSchemeMutation += HandleBeforeSchemeMutation;
            boardManager.OnModuleAdded += BindModule;
            boardManager.OnModuleRemoved += UnbindModule;

            var placed = boardManager.PlacedModules;
            for (var i = 0; i < placed.Count; i++)
                BindModule(placed[i]);
        }

        if (pendingRestoreModule != null)
            StartCoroutine(RestorePendingModuleNextFrame());
    }

    private void OnDisable()
    {
        UnsubscribeRotationInput();

        if (boardManager != null)
        {
            boardManager.OnBeforeSchemeMutation -= HandleBeforeSchemeMutation;
            boardManager.OnModuleAdded -= BindModule;
            boardManager.OnModuleRemoved -= UnbindModule;
        }

        UnbindAllModules();
        hoveredModule = null;

        if (activeDraggingModule == null) return;

        if (isDraggingFromInventory)
        {
            Destroy(activeDraggingModule.gameObject);
        }
        else
        {
            activeDraggingModule.SetDragging(false);
            pendingRestoreModule = activeDraggingModule;
        }

        activeDraggingModule = null;
        isDraggingFromInventory = false;
    }

    public HexModuleUI BeginDragFromInventory(OpticalModuleSO moduleData, PointerEventData eventData)
    {
        if (boardManager == null || !boardManager.HasModuleInInventory(moduleData)) return null;

        CancelActiveDrag(recalculate: false);

        var targetLayer = GetActiveDragSpace();
        var instance = boardManager.CreateModulePreview(moduleData, targetLayer);
        if (instance == null) return null;

        instance.SetLocalScale(boardManager.GetModuleDragScale(targetLayer));
        instance.SetDragging(true);
        instance.transform.SetAsLastSibling();
        instance.SetPositionInRect(targetLayer, eventData);

        activeDraggingModule = instance;
        isDraggingFromInventory = true;
        return instance;
    }

    public void UpdateDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module || module == null) return;
        module.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    public void EndDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module) return;
        FinishActiveDrag(eventData);
    }

    public void CancelDragFromInventory(HexModuleUI module)
    {
        if (activeDraggingModule == module)
            CancelActiveDrag(recalculate: true);
    }

    public void CancelActiveDrag() => CancelActiveDrag(recalculate: true);

    private void CancelActiveDrag(bool recalculate)
    {
        if (activeDraggingModule == null) return;

        var module = activeDraggingModule;
        var fromInventory = isDraggingFromInventory;

        activeDraggingModule = null;
        isDraggingFromInventory = false;

        if (fromInventory)
        {
            Destroy(module.gameObject);
            return;
        }

        if (boardManager != null)
            boardManager.ReturnModuleToCurrentCell(module, recalculate);
    }

    private void FinishActiveDrag(PointerEventData eventData)
    {
        var module = activeDraggingModule;
        var fromInventory = isDraggingFromInventory;

        activeDraggingModule = null;
        isDraggingFromInventory = false;

        if (module == null || boardManager == null) return;

        var droppedOnCell = TryGetCellUnderPointer(eventData, out var targetCell);

        if (fromInventory)
        {
            if (droppedOnCell && boardManager.TryPlaceDraggedFromInventory(module, targetCell))
            {
                hoveredModule = module;
                return;
            }

            Destroy(module.gameObject);
            return;
        }

        if (droppedOnCell)
        {
            boardManager.CompleteModuleMove(module, targetCell);
            hoveredModule = module;
            return;
        }

        boardManager.RemoveModule(module, returnToInventory: true);
    }

    private IEnumerator RestorePendingModuleNextFrame()
    {
        yield return null;

        var module = pendingRestoreModule;
        pendingRestoreModule = null;

        if (module == null || boardManager == null) yield break;

        boardManager.ReturnModuleToCurrentCell(module, recalculate: true);
    }

    private void HandleBeforeSchemeMutation()
    {
        CancelActiveDrag(recalculate: false);
    }

    private void BindModule(HexModuleUI module)
    {
        if (module == null || !boundModules.Add(module)) return;

        module.OnPointerEntered += HandleModulePointerEntered;
        module.OnPointerExited += HandleModulePointerExited;
        module.OnRightClicked += HandleModuleRightClicked;
        module.OnDragStarted += HandleModuleDragStarted;
        module.OnDragged += HandleModuleDragged;
        module.OnDragEnded += HandleModuleDragEnded;
    }

    private void UnbindModule(HexModuleUI module)
    {
        if (module == null || !boundModules.Remove(module)) return;

        if (hoveredModule == module) hoveredModule = null;
        if (pendingRestoreModule == module) pendingRestoreModule = null;

        module.OnPointerEntered -= HandleModulePointerEntered;
        module.OnPointerExited -= HandleModulePointerExited;
        module.OnRightClicked -= HandleModuleRightClicked;
        module.OnDragStarted -= HandleModuleDragStarted;
        module.OnDragged -= HandleModuleDragged;
        module.OnDragEnded -= HandleModuleDragEnded;
    }

    private void UnbindAllModules()
    {
        foreach (var module in boundModules)
        {
            if (module == null) continue;

            module.OnPointerEntered -= HandleModulePointerEntered;
            module.OnPointerExited -= HandleModulePointerExited;
            module.OnRightClicked -= HandleModuleRightClicked;
            module.OnDragStarted -= HandleModuleDragStarted;
            module.OnDragged -= HandleModuleDragged;
            module.OnDragEnded -= HandleModuleDragEnded;
        }

        boundModules.Clear();
    }

    private void HandleModulePointerEntered(HexModuleUI module) => hoveredModule = module;

    private void HandleModulePointerExited(HexModuleUI module)
    {
        if (hoveredModule == module)
            hoveredModule = null;
    }

    private void HandleModuleRightClicked(HexModuleUI module)
    {
        if (module == null || module.IsDragging || boardManager == null) return;

        module.Rotate(1);
        boardManager.RecalculateDraft();
    }

    private void HandleModuleDragStarted(HexModuleUI module, PointerEventData eventData)
    {
        if (module == null || activeDraggingModule != null || boardManager == null) return;

        activeDraggingModule = module;
        isDraggingFromInventory = false;

        MoveModuleToDragLayer(module);
        module.SetDragging(true);
        module.SetPositionInRect(GetActiveDragSpace(), eventData);

        boardManager.RecalculateDraft();
    }

    private void HandleModuleDragged(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module || module == null) return;
        module.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    private void HandleModuleDragEnded(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDraggingModule != module) return;
        FinishActiveDrag(eventData);
    }

    private void SubscribeRotationInput()
    {
        if (rotateClockwiseAction != null && rotateClockwiseAction.action != null)
        {
            rotateClockwiseAction.action.Enable();
            rotateClockwiseAction.action.performed += HandleRotateClockwise;
        }

        if (rotateCounterClockwiseAction != null && rotateCounterClockwiseAction.action != null)
        {
            rotateCounterClockwiseAction.action.Enable();
            rotateCounterClockwiseAction.action.performed += HandleRotateCounterClockwise;
        }
    }

    private void UnsubscribeRotationInput()
    {
        if (rotateClockwiseAction != null && rotateClockwiseAction.action != null)
            rotateClockwiseAction.action.performed -= HandleRotateClockwise;

        if (rotateCounterClockwiseAction != null && rotateCounterClockwiseAction.action != null)
            rotateCounterClockwiseAction.action.performed -= HandleRotateCounterClockwise;
    }

    private void HandleRotateClockwise(InputAction.CallbackContext _) => RotateTargetModule(1);

    private void HandleRotateCounterClockwise(InputAction.CallbackContext _) => RotateTargetModule(-1);

    private void RotateTargetModule(int stepDelta)
    {
        var target = activeDraggingModule != null ? activeDraggingModule : hoveredModule;
        if (target == null) return;

        target.Rotate(stepDelta);

        if (!target.IsDragging && boardManager != null)
            boardManager.RecalculateDraft();
    }

    private RectTransform GetActiveDragSpace()
    {
        if (dragLayer != null) return dragLayer;
        return boardManager != null ? boardManager.ModulesContainer : null;
    }

    private void MoveModuleToDragLayer(HexModuleUI module)
    {
        var targetLayer = GetActiveDragSpace();
        if (targetLayer != null && module.transform.parent != targetLayer)
            module.transform.SetParent(targetLayer, worldPositionStays: true);

        module.transform.SetAsLastSibling();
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