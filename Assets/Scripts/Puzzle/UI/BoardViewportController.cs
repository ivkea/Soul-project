using UnityEngine;
using UnityEngine.EventSystems;

public class BoardViewportController : MonoBehaviour,
    IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Ссылки")]
    [SerializeField] private RectTransform viewportRect;
    [SerializeField] private RectTransform boardContent;

    [Header("Зум")]
    [SerializeField] private float minZoom = 0.6f;
    [SerializeField] private float maxZoom = 2f;
    [SerializeField] private float zoomStep = 0.12f;

    [Header("Перетаскивание")]
    [SerializeField] private Vector2 maxPanOffset = new(420f, 320f);
    [SerializeField] private bool panWithLeftMouse = true;
    [SerializeField] private bool panWithMiddleMouse = true;

    private float currentZoom = 1f;
    private bool isDragging;
    private Vector2 lastDragLocalPos;

    private void Reset()
    {
        viewportRect = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (boardContent != null)
            currentZoom = Mathf.Clamp(boardContent.localScale.x, minZoom, maxZoom);
    }

    public void ResetView()
    {
        currentZoom = 1f;

        if (boardContent != null)
        {
            boardContent.localScale = Vector3.one;
            boardContent.anchoredPosition = Vector2.zero;
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (viewportRect == null || boardContent == null) return;

        var scrollDir = Mathf.Sign(eventData.scrollDelta.y);
        if (Mathf.Approximately(scrollDir, 0f)) return;

        var oldZoom = currentZoom;
        var targetZoom = Mathf.Clamp(currentZoom + scrollDir * zoomStep, minZoom, maxZoom);
        if (Mathf.Approximately(oldZoom, targetZoom)) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect, eventData.position, eventData.pressEventCamera, out var mouseInViewport))
        {
            var offsetFromPivot = mouseInViewport - boardContent.anchoredPosition;
            var scaleRatio = targetZoom / oldZoom;

            currentZoom = targetZoom;
            boardContent.localScale = Vector3.one * currentZoom;
            boardContent.anchoredPosition = mouseInViewport - offsetFromPivot * scaleRatio;
            ClampBoardPosition();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanPanWithButton(eventData.button) || viewportRect == null) return;

        isDragging = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            viewportRect, eventData.position, eventData.pressEventCamera, out lastDragLocalPos);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || viewportRect == null || boardContent == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect, eventData.position, eventData.pressEventCamera, out var currentLocalPos))
        {
            var delta = currentLocalPos - lastDragLocalPos;
            lastDragLocalPos = currentLocalPos;

            boardContent.anchoredPosition += delta;
            ClampBoardPosition();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private bool CanPanWithButton(PointerEventData.InputButton button) =>
        (panWithLeftMouse && button == PointerEventData.InputButton.Left) ||
        (panWithMiddleMouse && button == PointerEventData.InputButton.Middle);

    private void ClampBoardPosition()
    {
        if (boardContent == null) return;

        var limitX = maxPanOffset.x * currentZoom;
        var limitY = maxPanOffset.y * currentZoom;

        var pos = boardContent.anchoredPosition;
        pos.x = Mathf.Clamp(pos.x, -limitX, limitX);
        pos.y = Mathf.Clamp(pos.y, -limitY, limitY);
        boardContent.anchoredPosition = pos;
    }
}