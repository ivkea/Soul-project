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

    [Header("Настройка 6-позиционного переключателя (60°)")]
    [Tooltip("Сдвиг визуала стрелки: 0 если на спрайте смотрит вправо, -90 если вверх.")]
    [SerializeField] private float visualAngleOffset = -90f;
    [SerializeField] private bool enableScrollStep = true;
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
        AngleDegrees = OpticalBoardModel.SnapCoreAngle(AngleDegrees);
        ApplyVisual();
    }

    private void OnDisable()
    {
        isDragging = false;
    }

    public void SetAngleWithoutNotify(float angleDegrees)
    {
        var snapped = OpticalBoardModel.SnapCoreAngle(angleDegrees);
        if (isDragging && Mathf.Approximately(AngleDegrees, snapped))
            return;

        AngleDegrees = snapped;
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

        var step = Mathf.Sign(scrollY) * 60f;
        ApplySnappedAngle(AngleDegrees + step, notify: true);
    }

    private void UpdateAngleFromPointer(PointerEventData eventData)
    {
        if (dialRect == null) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dialRect, eventData.position, eventData.pressEventCamera, out var localPoint))
        {
            return;
        }

        var dir = localPoint - dialRect.rect.center;
        if (dir.sqrMagnitude < 16f) return;

        var rawAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        ApplySnappedAngle(rawAngle, notify: true);
    }

    private void ApplySnappedAngle(float rawAngle, bool notify)
    {
        var snapped = OpticalBoardModel.SnapCoreAngle(rawAngle);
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