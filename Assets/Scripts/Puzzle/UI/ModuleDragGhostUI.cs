using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class ModuleDragGhostUI : MonoBehaviour
{
    [Header("Компоненты")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image iconImage;

    [Header("Ввод (Input System)")]
    [SerializeField] private InputActionReference rotateClockwiseAction;
    [SerializeField] private InputActionReference rotateCounterClockwiseAction;

    [Header("Визуал")]
    [Range(0.2f, 1f)]
    [SerializeField] private float dragAlpha = 0.85f;

    private RectTransform layerRect;
    private bool isSubscribedToInput;

    public int RotationStep { get; private set; }

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
            canvasGroup.blocksRaycasts = false;
    }

    private void OnDisable()
    {
        UnsubscribeRotationInput();
    }

    public void Begin(OpticalModuleSO moduleData, RectTransform dragLayer, PointerEventData eventData)
    {
        layerRect = dragLayer;
        RotationStep = 0;

        if (rectTransform != null)
            rectTransform.localRotation = Quaternion.identity;

        if (iconImage != null)
        {
            var hasIcon = moduleData != null && moduleData.Icon != null;
            iconImage.enabled = hasIcon;
            iconImage.sprite = hasIcon ? moduleData.Icon : null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = dragAlpha;
        }

        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        UpdatePosition(eventData);
        SubscribeRotationInput();
    }

    public void UpdatePosition(PointerEventData eventData)
    {
        if (layerRect == null || rectTransform == null) return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                layerRect, eventData.position, eventData.pressEventCamera, out var localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    public void End()
    {
        UnsubscribeRotationInput();
        gameObject.SetActive(false);
    }

    private void Rotate(int stepDelta)
    {
        RotationStep = ((RotationStep + stepDelta) % 6 + 6) % 6;

        if (rectTransform != null)
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, -RotationStep * 60f);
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
}