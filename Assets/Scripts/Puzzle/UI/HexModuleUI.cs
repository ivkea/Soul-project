using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CanvasGroup))]
public class HexModuleUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Настройки поворота")]
    [SerializeField] private Key rotateClockwiseKey = Key.E;
    [SerializeField] private Key rotateCounterClockwiseKey = Key.Q;
    [SerializeField] private Key quickRotateKey = Key.R;

    private RectTransform _rectTransform;
    private RectTransform _containerRect;
    private CanvasGroup _canvasGroup;
    private bool _isDragging;

    public HexCellUI CurrentCell { get; private set; }

    public int RotationStep { get; private set; }

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Initialize(RectTransform modulesContainer, HexCellUI startCell)
    {
        _containerRect = modulesContainer;
        SetCell(startCell);
    }

    public void SetCell(HexCellUI newCell)
    {
        if (CurrentCell != null && CurrentCell.Occupant == this)
        {
            CurrentCell.Occupant = null;
        }

        CurrentCell = newCell;

        if (CurrentCell != null)
        {
            CurrentCell.Occupant = this;
            SnapToCurrentCell();
        }
    }

    public void SnapToCurrentCell()
    {
        if (CurrentCell != null)
        {
            _rectTransform.anchoredPosition = CurrentCell.RectTransform.anchoredPosition;
        }
    }

    public void Rotate(int stepDelta)
    {
        RotationStep = (RotationStep + stepDelta % 6 + 6) % 6;
        _rectTransform.localRotation = Quaternion.Euler(0f, 0f, -RotationStep * 60f);
    }

    private void Update()
    {
        if (!_isDragging || Keyboard.current == null) return;

        var kb = Keyboard.current;
        if (kb[quickRotateKey].wasPressedThisFrame || kb[rotateClockwiseKey].wasPressedThisFrame)
        {
            Rotate(1);
        }
        else if (kb[rotateCounterClockwiseKey].wasPressedThisFrame)
        {
            Rotate(-1);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        _isDragging = true;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.alpha = 0.85f;
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging || _containerRect == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _containerRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
        {
            _rectTransform.anchoredPosition = localPoint;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;

        _isDragging = false;
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.alpha = 1f;

        SnapToCurrentCell();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            Rotate(1);
        }
    }
}