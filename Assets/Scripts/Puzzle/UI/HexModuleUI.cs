using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class HexModuleUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform opticsHolder;
    [SerializeField] private Image iconImage;

    [Header("Настройки перетаскивания")]
    [Range(0.2f, 1f)]
    [SerializeField] private float dragAlpha = 0.85f;

    private bool isPointerDragging;

    public HexCoords Coords { get; private set; }
    public OpticalModuleSO ModuleData { get; private set; }
    public int RotationStep { get; private set; }
    public float RotationAngle => ModuleData != null
        ? ModuleData.GetRotationAngle(RotationStep)
        : -RotationStep * 60f;
    public bool IsPreview { get; private set; }
    public bool IsHiddenForDrag { get; private set; }

    public event Action<HexModuleUI> OnPointerEntered;
    public event Action<HexModuleUI> OnPointerExited;
    public event Action<HexModuleUI> OnRightClicked;
    public event Action<HexModuleUI, PointerEventData> OnDragStarted;
    public event Action<HexModuleUI, PointerEventData> OnDragged;
    public event Action<HexModuleUI, PointerEventData> OnDragEnded;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnDisable()
    {
        isPointerDragging = false;
    }

    private void OnDestroy()
    {
        if (opticsHolder != null && opticsHolder.parent != transform)
            Destroy(opticsHolder.gameObject);
    }

    public void Setup(OpticalModuleSO moduleData, int rotationStep = 0)
    {
        ModuleData = moduleData;
        RotationStep = ModuleData != null
            ? ModuleData.NormalizeRotationStep(rotationStep)
            : OpticalBoardModel.NormalizeRotationStep(rotationStep);

        if (iconImage != null)
        {
            var hasIcon = moduleData != null && moduleData.Icon != null;
            iconImage.enabled = hasIcon;
            iconImage.sprite = hasIcon ? moduleData.Icon : null;
            iconImage.preserveAspect = true;

            var iconRect = iconImage.rectTransform;
            iconRect.pivot = moduleData != null ? moduleData.IconPivot : new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.localRotation = moduleData != null
                ? Quaternion.Euler(0f, 0f, moduleData.IconRotationOffset)
                : Quaternion.identity;
        }

        ApplyRotationVisual();
    }

    public void SetBoardPlacement(HexCoords coords, Vector2 boardLocalPosition, int rotationStep)
    {
        Coords = coords;
        RotationStep = ModuleData != null
            ? ModuleData.NormalizeRotationStep(rotationStep)
            : OpticalBoardModel.NormalizeRotationStep(rotationStep);

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition3D = new Vector3(boardLocalPosition.x, boardLocalPosition.y, 0f);
            rectTransform.localScale = Vector3.one;
        }

        ApplyRotationVisual();
    }

    public void SetRotationStep(int rotationStep)
    {
        RotationStep = ModuleData != null
            ? ModuleData.NormalizeRotationStep(rotationStep)
            : OpticalBoardModel.NormalizeRotationStep(rotationStep);
        ApplyRotationVisual();
    }

    public void Rotate(int stepDelta)
    {
        SetRotationStep(RotationStep + stepDelta);
    }

    public void SetPreviewMode(bool preview)
    {
        IsPreview = preview;

        if (preview)
            ReattachOpticsToSelf();

        if (canvasGroup == null) return;

        canvasGroup.blocksRaycasts = !preview;
        canvasGroup.alpha = preview ? dragAlpha : 1f;
    }

    public void SetHiddenForDrag(bool hidden)
    {
        IsHiddenForDrag = hidden;

        if (opticsHolder != null && opticsHolder.gameObject.activeSelf == hidden)
            opticsHolder.gameObject.SetActive(!hidden);

        if (canvasGroup == null) return;

        canvasGroup.blocksRaycasts = !hidden;
        canvasGroup.alpha = hidden ? 0f : 1f;
    }

    public void AttachOpticsToLayer(RectTransform opticsLayer)
    {
        if (opticsHolder == null || opticsLayer == null || IsPreview) return;

        if (opticsHolder.parent != opticsLayer)
            opticsHolder.SetParent(opticsLayer, worldPositionStays: false);

        SyncOpticsVisual();
    }

    public void ReattachOpticsToSelf()
    {
        if (opticsHolder == null) return;

        if (opticsHolder.parent != transform)
            opticsHolder.SetParent(transform, worldPositionStays: false);

        opticsHolder.anchoredPosition3D = Vector3.zero;
        opticsHolder.localRotation = Quaternion.identity;
        opticsHolder.localScale = Vector3.one;
    }

    public void SetLocalScale(Vector3 scale)
    {
        if (rectTransform != null)
            rectTransform.localScale = scale;
    }

    public void SetPositionInRect(RectTransform space, PointerEventData eventData)
    {
        if (space == null || rectTransform == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                space, eventData.position, eventData.pressEventCamera, out var localPoint))
        {
            rectTransform.localPosition = new Vector3(localPoint.x, localPoint.y, 0f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsPreview && !IsHiddenForDrag)
            OnPointerEntered?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData) => OnPointerExited?.Invoke(this);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.dragging || isPointerDragging || IsPreview || IsHiddenForDrag) return;

        if (eventData.button == PointerEventData.InputButton.Right)
            OnRightClicked?.Invoke(this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (IsPreview || IsHiddenForDrag || eventData.button != PointerEventData.InputButton.Left)
            return;

        isPointerDragging = true;
        OnDragStarted?.Invoke(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isPointerDragging) return;
        OnDragged?.Invoke(this, eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isPointerDragging) return;

        isPointerDragging = false;
        OnDragEnded?.Invoke(this, eventData);
    }

    private void ApplyRotationVisual()
    {
        if (rectTransform != null)
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, RotationAngle);

        SyncOpticsVisual();
    }

    private void SyncOpticsVisual()
    {
        if (opticsHolder == null || rectTransform == null || opticsHolder.parent == transform)
            return;

        opticsHolder.anchoredPosition3D = rectTransform.anchoredPosition3D;
        opticsHolder.localRotation = rectTransform.localRotation;
        opticsHolder.localScale = rectTransform.localScale;
    }
}