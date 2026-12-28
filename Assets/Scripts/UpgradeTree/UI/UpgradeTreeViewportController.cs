using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UpgradeTreeViewportController : MonoBehaviour,
    IScrollHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Ссылки")]
    [SerializeField] private RectTransform viewportRect;
    [SerializeField] private RectTransform contentRect;
    [SerializeField] private Button centerButton;

    [Header("Зум")]
    [Min(0.2f)]
    [SerializeField] private float minZoom = 0.5f;
    [Min(0.2f)]
    [SerializeField] private float initialZoom = 0.78f;
    [Min(0.5f)]
    [SerializeField] private float maxZoom = 1.6f;
    [Min(0.02f)]
    [SerializeField] private float zoomStep = 0.12f;
    [Min(1f)]
    [SerializeField] private float smoothSpeed = 14f;

    [Header("Панорамирование")]
    [SerializeField] private Vector2 maxPanOffset = new(700f, 550f);
    [SerializeField] private bool panWithLeftMouse = true;
    [SerializeField] private bool panWithMiddleMouse = true;
    [SerializeField] private bool resetOnEnable = false;

    private float currentZoom = 1f;
    private float targetZoom = 1f;
    private Vector2 targetPosition;
    private bool isDragging;
    private Vector2 lastDragLocalPos;

    private void Reset()
    {
        viewportRect = GetComponent<RectTransform>();
    }

    private void Awake()
    {
        if (contentRect != null)
        {
            currentZoom = Mathf.Clamp(contentRect.localScale.x, minZoom, maxZoom);
            targetZoom = currentZoom;
            targetPosition = contentRect.anchoredPosition;
        }
    }

    private void OnEnable()
    {
        if (centerButton != null)
            centerButton.onClick.AddListener(HandleCenterClicked);

        if (resetOnEnable)
            ResetView(instant: true);
    }

    private void OnDisable()
    {
        if (centerButton != null)
            centerButton.onClick.RemoveListener(HandleCenterClicked);

        isDragging = false;
    }

    private void Update()
    {
        if (contentRect == null) return;

        var t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);

        if (!Mathf.Approximately(currentZoom, targetZoom))
        {
            currentZoom = Mathf.Lerp(currentZoom, targetZoom, t);
            if (Mathf.Abs(currentZoom - targetZoom) < 0.001f)
                currentZoom = targetZoom;

            contentRect.localScale = Vector3.one * currentZoom;
        }

        var currentPos = contentRect.anchoredPosition;
        if ((currentPos - targetPosition).sqrMagnitude > 0.01f)
        {
            contentRect.anchoredPosition = Vector2.Lerp(currentPos, targetPosition, t);
        }
        else if (currentPos != targetPosition)
        {
            contentRect.anchoredPosition = targetPosition;
        }
    }

    public void ResetView(bool instant = false)
    {
        var baseZoom = Mathf.Clamp(initialZoom, minZoom, maxZoom);
        targetZoom = baseZoom;
        targetPosition = Vector2.zero;

        if (!instant || contentRect == null) return;

        currentZoom = baseZoom;
        contentRect.localScale = Vector3.one * baseZoom;
        contentRect.anchoredPosition = Vector2.zero;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (viewportRect == null || contentRect == null) return;

        var scrollDir = Mathf.Sign(eventData.scrollDelta.y);
        if (Mathf.Approximately(scrollDir, 0f)) return;

        var oldTargetZoom = targetZoom;
        var nextZoom = Mathf.Clamp(targetZoom + scrollDir * zoomStep, minZoom, maxZoom);
        if (Mathf.Approximately(oldTargetZoom, nextZoom)) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect, eventData.position, eventData.pressEventCamera, out var mouseInViewport))
        {
            var offsetFromPivot = mouseInViewport - targetPosition;
            var scaleRatio = nextZoom / oldTargetZoom;

            targetZoom = nextZoom;
            targetPosition = ClampPosition(mouseInViewport - offsetFromPivot * scaleRatio, targetZoom);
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
        if (!isDragging || viewportRect == null || contentRect == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewportRect, eventData.position, eventData.pressEventCamera, out var currentLocalPos))
        {
            var delta = currentLocalPos - lastDragLocalPos;
            lastDragLocalPos = currentLocalPos;

            targetPosition = ClampPosition(targetPosition + delta, targetZoom);
            contentRect.anchoredPosition = targetPosition;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private void HandleCenterClicked() => ResetView(instant: false);

    private bool CanPanWithButton(PointerEventData.InputButton button) =>
        (panWithLeftMouse && button == PointerEventData.InputButton.Left)
        || (panWithMiddleMouse && button == PointerEventData.InputButton.Middle);

    private Vector2 ClampPosition(Vector2 pos, float zoom)
    {
        var limitX = maxPanOffset.x * zoom;
        var limitY = maxPanOffset.y * zoom;

        return new Vector2(
            Mathf.Clamp(pos.x, -limitX, limitX),
            Mathf.Clamp(pos.y, -limitY, limitY));
    }
}