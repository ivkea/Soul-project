using System;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class CoreDialUI : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform dialRect;
    [SerializeField] private RectTransform knobVisual;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Настройка вращения")]
    [Tooltip("Сдвиг визуала стрелки: 0 если на спрайте смотрит вправо, -90 если вверх.")]
    [SerializeField] private float visualAngleOffset = -90f;
    [Tooltip("Сколько градусов даёт 1 px движения по касательной. Меньше = тяжелее и точнее.")]
    [Range(0.1f, 1.5f)]
    [SerializeField] private float degreesPerPixel = 0.35f;
    [Tooltip("Радиус мягкой зоны у центра: ближе к оси усилие плавно гасится, перескока через центр нет.")]
    [Min(1f)]
    [SerializeField] private float centerSoftRadius = 35f;
    [Tooltip("Максимум градусов за один кадр драга (защита от резких рывков мыши).")]
    [Min(1f)]
    [SerializeField] private float maxDegreesPerDragEvent = 25f;

    [Header("Точный шаг колёсиком")]
    [SerializeField] private bool enableScrollStep = true;
    [Min(1f)]
    [SerializeField] private float scrollStepDegrees = 1f;

    [Header("Неактивное состояние")]
    [Range(0.2f, 1f)]
    [SerializeField] private float disabledAlpha = 0.45f;

    private bool isInteractable = true;
    private bool isDragging;
    private Vector2 lastLocalPos;
    private float accumulatedAngle;

    public float AngleDegrees { get; private set; }

    public event Action<float> OnAngleChanged;

    private void Reset()
    {
        dialRect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        accumulatedAngle = AngleDegrees;
        ApplyVisual();
    }

    private void OnDisable()
    {
        isDragging = false;
    }

    public void SetAngleWithoutNotify(float angleDegrees)
    {
        var snapped = Mathf.Repeat(Mathf.Round(angleDegrees), 360f);
        if (isDragging && Mathf.Approximately(AngleDegrees, snapped))
            return;

        AngleDegrees = snapped;
        accumulatedAngle = snapped;
        ApplyVisual();
    }

    public void SetInteractable(bool interactable)
    {
        isInteractable = interactable;

        if (!interactable)
            isDragging = false;

        if (canvasGroup != null)
            canvasGroup.alpha = interactable ? 1f : disabledAlpha;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isInteractable || eventData.button != PointerEventData.InputButton.Left) return;
        if (!TryGetLocalPointerPosition(eventData, out lastLocalPos)) return;

        isDragging = true;
        accumulatedAngle = AngleDegrees;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isInteractable || !isDragging) return;
        if (!TryGetLocalPointerPosition(eventData, out var currentLocalPos)) return;

        var delta = currentLocalPos - lastLocalPos;
        if (delta.sqrMagnitude < 0.0001f)
            return;

        var center = dialRect.rect.center;
        var midRadius = (lastLocalPos + currentLocalPos) * 0.5f - center;
        lastLocalPos = currentLocalPos;

        var cross = midRadius.x * delta.y - midRadius.y * delta.x;
        var effectiveRadius = Mathf.Max(midRadius.magnitude, centerSoftRadius);
        var tangentialPixels = cross / effectiveRadius;

        var angleDelta = Mathf.Clamp(
            tangentialPixels * degreesPerPixel,
            -maxDegreesPerDragEvent,
            maxDegreesPerDragEvent);

        accumulatedAngle = Mathf.Repeat(accumulatedAngle + angleDelta, 360f);
        ApplySnappedAngle(accumulatedAngle, notify: true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            isDragging = false;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (!isInteractable || !enableScrollStep) return;

        var scrollY = eventData.scrollDelta.y;
        if (Mathf.Approximately(scrollY, 0f)) return;

        var step = Mathf.Sign(scrollY) * scrollStepDegrees;
        accumulatedAngle = Mathf.Repeat(AngleDegrees + step, 360f);
        ApplySnappedAngle(accumulatedAngle, notify: true);
    }

    private bool TryGetLocalPointerPosition(PointerEventData eventData, out Vector2 localPoint)
    {
        if (dialRect == null)
        {
            localPoint = Vector2.zero;
            return false;
        }

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dialRect, eventData.position, eventData.pressEventCamera, out localPoint);
    }

    private void ApplySnappedAngle(float rawAngle, bool notify)
    {
        var snapped = Mathf.Repeat(Mathf.Round(rawAngle), 360f);
        var changed = !Mathf.Approximately(AngleDegrees, snapped);

        AngleDegrees = snapped;
        ApplyVisual();

        if (notify && changed)
            OnAngleChanged?.Invoke(AngleDegrees);
    }

    private void ApplyVisual()
    {
        if (knobVisual != null)
            knobVisual.localRotation = Quaternion.Euler(0f, 0f, AngleDegrees + visualAngleOffset);
    }
}