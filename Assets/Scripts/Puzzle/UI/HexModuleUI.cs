using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class HexModuleUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;

    [Header("Настройки перетаскивания")]
    [Range(0.2f, 1f)]
    [SerializeField] private float dragAlpha = 0.85f;

    private RectTransform containerRect;
    private bool isDragging;
    private bool isHovered;
    private bool isSubscribedToInput;

    public HexCellUI CurrentCell { get; private set; }
    public OpticalModuleSO ModuleData { get; private set; }
    public int RotationStep { get; private set; }
    public float RotationAngle => -RotationStep * 60f;
    public bool IsDragging => isDragging;

    public event Action<HexModuleUI> OnStateChanged;
    public event Action<HexModuleUI> OnDroppedOutside;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        isHovered = false;
        isDragging = false;
        UnsubscribeRotationInput();
    }

    public void Initialize(RectTransform modulesContainer, HexCellUI startCell, OpticalModuleSO moduleData)
    {
        containerRect = modulesContainer;
        ModuleData = moduleData;

        if (iconImage != null && moduleData != null && moduleData.Icon != null)
            iconImage.sprite = moduleData.Icon;

        SetCell(startCell);
    }

    public bool TryMoveToCell(HexCellUI targetCell)
    {
        if (targetCell == null || targetCell == CurrentCell || !targetCell.CanPlaceModule)
            return false;

        SetCell(targetCell);
        return true;
    }

    public void SetCell(HexCellUI newCell)
    {
        if (CurrentCell != null)
            CurrentCell.SetOccupied(false);

        CurrentCell = newCell;

        if (CurrentCell != null)
        {
            CurrentCell.SetOccupied(true);
            SnapToCurrentCell();
        }

        OnStateChanged?.Invoke(this);
    }

    public void DetachFromCell()
    {
        if (CurrentCell == null) return;

        CurrentCell.SetOccupied(false);
        CurrentCell = null;
        OnStateChanged?.Invoke(this);
    }

    public void SnapToCurrentCell()
    {
        if (CurrentCell != null && rectTransform != null)
            rectTransform.anchoredPosition = CurrentCell.BoardLocalPosition;
    }

    public void Rotate(int stepDelta)
    {
        RotationStep = ((RotationStep + stepDelta) % 6 + 6) % 6;

        if (rectTransform != null)
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, RotationAngle);

        if (!isDragging)
            OnStateChanged?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateRotationInputSubscription();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateRotationInputSubscription();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        isDragging = true;
        UpdateRotationInputSubscription();
        SetDragVisualState(true);
        transform.SetAsLastSibling();

        OnStateChanged?.Invoke(this);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || containerRect == null || rectTransform == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                containerRect, eventData.position, eventData.pressEventCamera, out var localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;

        var droppedOnCell = TryGetCellUnderPointer(eventData, out var targetCell);

        isDragging = false;
        SetDragVisualState(false);
        UpdateRotationInputSubscription();

        if (droppedOnCell)
        {
            if (!TryMoveToCell(targetCell))
            {
                SnapToCurrentCell();
                OnStateChanged?.Invoke(this);
            }

            return;
        }

        if (OnDroppedOutside != null)
        {
            OnDroppedOutside.Invoke(this);
        }
        else
        {
            SnapToCurrentCell();
            OnStateChanged?.Invoke(this);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging) return;

        if (eventData.button == PointerEventData.InputButton.Right)
            Rotate(1);
    }

    private void UpdateRotationInputSubscription()
    {
        if (isHovered || isDragging)
            SubscribeRotationInput();
        else
            UnsubscribeRotationInput();
    }

    private void SubscribeRotationInput()
    {
        if (isSubscribedToInput) return;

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

        isSubscribedToInput = true;
    }

    private void UnsubscribeRotationInput()
    {
        if (!isSubscribedToInput) return;

        if (rotateClockwiseAction != null && rotateClockwiseAction.action != null)
            rotateClockwiseAction.action.performed -= HandleRotateClockwise;

        if (rotateCounterClockwiseAction != null && rotateCounterClockwiseAction.action != null)
            rotateCounterClockwiseAction.action.performed -= HandleRotateCounterClockwise;

        isSubscribedToInput = false;
    }

    private void HandleRotateClockwise(InputAction.CallbackContext _) => Rotate(1);

    private void HandleRotateCounterClockwise(InputAction.CallbackContext _) => Rotate(-1);

    private void SetDragVisualState(bool dragging)
    {
        if (canvasGroup == null) return;

        canvasGroup.blocksRaycasts = !dragging;
        canvasGroup.alpha = dragging ? dragAlpha : 1f;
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