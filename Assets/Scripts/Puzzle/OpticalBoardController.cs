using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class OpticalBoardController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private OpticalBoardManager boardManager;
    [SerializeField] private BoardView boardView;
    [SerializeField] private RectTransform dragLayer;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;

    private HexModuleUI hoveredModule;
    private HexModuleUI activeDragPreview;
    private HexModuleUI dragSourceModule;
    private OpticalModuleSO dragModuleData;
    private HexCoords dragSourceCoords;
    private int dragRotationStep;
    private bool isDraggingFromInventory;

    private void OnEnable()
    {
        SubscribeRotationInput();

        if (boardManager != null)
            boardManager.OnBeforeSchemeMutation += HandleBeforeSchemeMutation;

        if (boardView != null)
        {
            boardView.OnModulePointerEntered += HandleModulePointerEntered;
            boardView.OnModulePointerExited += HandleModulePointerExited;
            boardView.OnModuleRightClicked += HandleModuleRightClicked;
            boardView.OnModuleDragStarted += HandleModuleDragStarted;
            boardView.OnModuleDragged += HandleModuleDragged;
            boardView.OnModuleDragEnded += HandleModuleDragEnded;
        }
    }

    private void OnDisable()
    {
        UnsubscribeRotationInput();

        if (boardManager != null)
            boardManager.OnBeforeSchemeMutation -= HandleBeforeSchemeMutation;

        if (boardView != null)
        {
            boardView.OnModulePointerEntered -= HandleModulePointerEntered;
            boardView.OnModulePointerExited -= HandleModulePointerExited;
            boardView.OnModuleRightClicked -= HandleModuleRightClicked;
            boardView.OnModuleDragStarted -= HandleModuleDragStarted;
            boardView.OnModuleDragged -= HandleModuleDragged;
            boardView.OnModuleDragEnded -= HandleModuleDragEnded;
        }

        hoveredModule = null;
        CancelActiveDrag();
    }

    public HexModuleUI BeginDragFromInventory(OpticalModuleSO moduleData, PointerEventData eventData)
    {
        if (boardManager == null || boardView == null || !boardManager.HasModuleInInventory(moduleData))
            return null;

        CancelActiveDrag();

        var targetLayer = GetActiveDragSpace();
        var preview = boardView.CreateModulePreview(moduleData, targetLayer, rotationStep: 0);
        if (preview == null) return null;

        preview.SetLocalScale(boardView.GetModuleDragScale(targetLayer));
        preview.transform.SetAsLastSibling();
        preview.SetPositionInRect(targetLayer, eventData);

        activeDragPreview = preview;
        dragSourceModule = null;
        dragModuleData = moduleData;
        dragRotationStep = 0;
        isDraggingFromInventory = true;
        return preview;
    }

    public void UpdateDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDragPreview != module || module == null) return;
        module.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    public void EndDragFromInventory(HexModuleUI module, PointerEventData eventData)
    {
        if (activeDragPreview != module) return;
        FinishActiveDrag(eventData);
    }

    public void CancelDragFromInventory(HexModuleUI module)
    {
        if (activeDragPreview == module)
            CancelActiveDrag();
    }

    public void CancelActiveDrag()
    {
        if (activeDragPreview == null && dragSourceModule == null) return;

        var wasFromBoard = !isDraggingFromInventory;

        if (activeDragPreview != null)
            Destroy(activeDragPreview.gameObject);

        if (dragSourceModule != null)
            dragSourceModule.SetHiddenForDrag(false);

        ClearDragState();

        if (wasFromBoard && boardManager != null)
            boardManager.SetModuleDragging(null);
    }

    private void FinishActiveDrag(PointerEventData eventData)
    {
        var fromInventory = isDraggingFromInventory;
        var moduleData = dragModuleData;
        var sourceCoords = dragSourceCoords;
        var rotationStep = dragRotationStep;
        var sourceModule = dragSourceModule;

        if (activeDragPreview != null)
            Destroy(activeDragPreview.gameObject);

        ClearDragState();

        if (boardManager == null)
        {
            if (sourceModule != null)
                sourceModule.SetHiddenForDrag(false);
            return;
        }

        var droppedOnCell = TryGetCellUnderPointer(eventData, out var targetCell);

        if (fromInventory)
        {
            if (droppedOnCell && targetCell.CanPlaceModule)
                boardManager.TryPlaceFromInventory(moduleData, targetCell.Coords, rotationStep);
            return;
        }

        if (droppedOnCell)
        {
            var canDropHere = targetCell.Coords == sourceCoords || boardManager.CanPlaceModule(targetCell.Coords);
            if (canDropHere)
            {
                boardManager.TryMoveModule(sourceCoords, targetCell.Coords, rotationStep);
                return;
            }

            if (sourceModule != null)
                sourceModule.SetHiddenForDrag(false);

            boardManager.SetModuleDragging(null);
            return;
        }

        boardManager.TryRemoveModule(sourceCoords, returnToInventory: true);
    }

    private void HandleBeforeSchemeMutation() => CancelActiveDrag();

    private void HandleModulePointerEntered(HexModuleUI module) => hoveredModule = module;

    private void HandleModulePointerExited(HexModuleUI module)
    {
        if (hoveredModule == module)
            hoveredModule = null;
    }

    private void HandleModuleRightClicked(HexModuleUI module)
    {
        if (module == null || activeDragPreview != null || boardManager == null) return;
        boardManager.TryRotateModule(module.Coords, 1);
    }

    private void HandleModuleDragStarted(HexModuleUI module, PointerEventData eventData)
    {
        if (module == null || activeDragPreview != null || boardManager == null || boardView == null)
            return;

        var targetLayer = GetActiveDragSpace();
        var preview = boardView.CreateModulePreview(module.ModuleData, targetLayer, module.RotationStep);
        if (preview == null) return;

        preview.SetLocalScale(boardView.GetModuleDragScale(targetLayer));
        preview.transform.SetAsLastSibling();
        preview.SetPositionInRect(targetLayer, eventData);

        activeDragPreview = preview;
        dragSourceModule = module;
        dragModuleData = module.ModuleData;
        dragSourceCoords = module.Coords;
        dragRotationStep = module.RotationStep;
        isDraggingFromInventory = false;

        module.SetHiddenForDrag(true);
        boardManager.SetModuleDragging(dragSourceCoords);
    }

    private void HandleModuleDragged(HexModuleUI module, PointerEventData eventData)
    {
        if (dragSourceModule != module || activeDragPreview == null) return;
        activeDragPreview.SetPositionInRect(GetActiveDragSpace(), eventData);
    }

    private void HandleModuleDragEnded(HexModuleUI module, PointerEventData eventData)
    {
        if (dragSourceModule != module) return;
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
        if (activeDragPreview != null)
        {
            dragRotationStep = OpticalBoardModel.NormalizeRotationStep(dragRotationStep + stepDelta);
            activeDragPreview.SetRotationStep(dragRotationStep);
            return;
        }

        if (hoveredModule != null && boardManager != null)
            boardManager.TryRotateModule(hoveredModule.Coords, stepDelta);
    }

    private void ClearDragState()
    {
        activeDragPreview = null;
        dragSourceModule = null;
        dragModuleData = null;
        dragRotationStep = 0;
        isDraggingFromInventory = false;
    }

    private RectTransform GetActiveDragSpace()
    {
        if (dragLayer != null) return dragLayer;
        return boardView != null ? boardView.ModulesContainer : null;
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