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
    [Min(0f)]
    [SerializeField] private float minPointerRadius = 8f;
    [SerializeField] private bool enableScrollStep = true;
    [Min(1f)]
    [SerializeField] private float scrollStepDegrees = 1f;

    [Header("Неактивное состояние")]
    [Range(0.2f, 1f)]
    [SerializeField] private float disabledAlpha = 0.45f;

    private bool isInteractable = true;
    private bool isDragging;

    public float AngleDegrees { get; private set; }

    public event Action<float> OnAngleChanged;

    private void Reset()
    {
        dialRect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        ApplyVisual();
    }

    private void OnDisable()
    {
        isDragging = false;
    }

    public void SetAngleWithoutNotify(float angleDegrees)
    {
        SetAngleInternal(angleDegrees, notify: false);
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

        isDragging = true;
        UpdateAngleFromPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isInteractable || !isDragging) return;
        UpdateAngleFromPointer(eventData);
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
        SetAngleInternal(AngleDegrees + step, notify: true);
    }

    private void UpdateAngleFromPointer(PointerEventData eventData)
    {
        if (dialRect == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dialRect, eventData.position, eventData.pressEventCamera, out var localPoint))
        {
            return;
        }

        var fromCenter = localPoint - dialRect.rect.center;
        if (fromCenter.sqrMagnitude < minPointerRadius * minPointerRadius)
            return;

        var angle = Mathf.Atan2(fromCenter.y, fromCenter.x) * Mathf.Rad2Deg;
        SetAngleInternal(angle, notify: true);
    }

    private void SetAngleInternal(float rawAngle, bool notify)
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