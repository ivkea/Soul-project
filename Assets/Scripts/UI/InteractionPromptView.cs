using TMPro;
using UnityEngine;

public class InteractionPromptView : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerInteractor playerInteractor;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private RectTransform promptRect;
    [SerializeField] private TMP_Text promptText;

    [Header("Оформление")]
    [SerializeField] private Vector2 canvasOffset = new(0f, 24f);
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color lockedColor = new(0.8f, 0.55f, 0.55f, 1f);

    private IInteractable currentTarget;
    private RectTransform parentRect;
    private Canvas rootCanvas;
    private string lastPromptText;
    private bool hasCachedState;
    private bool lastCanInteract;

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        CacheCanvasRefs();
        SetVisible(false);
    }

    private void OnEnable()
    {
        CacheCanvasRefs();

        if (playerInteractor != null)
        {
            playerInteractor.OnTargetChanged += HandleTargetChanged;
            HandleTargetChanged(playerInteractor.CurrentTarget);
        }
    }

    private void OnDisable()
    {
        if (playerInteractor != null)
            playerInteractor.OnTargetChanged -= HandleTargetChanged;

        ResetTextCache();
        SetVisible(false);
    }

    private void LateUpdate()
    {
        if (currentTarget == null) return;

        if (currentTarget is UnityEngine.Object unityObj && unityObj == null)
        {
            HandleTargetChanged(null);
            return;
        }

        RefreshTextAndColor();
        UpdateScreenPosition();
    }

    private void HandleTargetChanged(IInteractable target)
    {
        currentTarget = target;
        ResetTextCache();

        var hasTarget = currentTarget != null;
        SetVisible(hasTarget);
        if (!hasTarget) return;

        RefreshTextAndColor();
        UpdateScreenPosition();
    }

    private void RefreshTextAndColor()
    {
        if (promptText == null || currentTarget == null) return;

        var nextText = currentTarget.InteractionPrompt;
        if (!hasCachedState || !string.Equals(lastPromptText, nextText, System.StringComparison.Ordinal))
        {
            lastPromptText = nextText;
            promptText.text = nextText;
        }

        var canInteract = currentTarget.CanInteract;
        if (!hasCachedState || lastCanInteract != canInteract)
        {
            lastCanInteract = canInteract;
            promptText.color = canInteract ? activeColor : lockedColor;
        }

        hasCachedState = true;
    }

    private void UpdateScreenPosition()
    {
        if (promptRect == null || currentTarget == null || worldCamera == null) return;

        var anchor = currentTarget.PromptAnchor;
        if (anchor == null) return;

        if (parentRect == null)
            CacheCanvasRefs();

        var screenPoint = worldCamera.WorldToScreenPoint(anchor.position);
        var isInFront = screenPoint.z >= 0f;
        SetVisible(isInFront);
        if (!isInFront || parentRect == null) return;

        var uiCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? rootCanvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, screenPoint, uiCamera, out var localPoint))
        {
            promptRect.localPosition = new Vector3(
                localPoint.x + canvasOffset.x,
                localPoint.y + canvasOffset.y,
                0f);
        }
    }

    private void CacheCanvasRefs()
    {
        if (promptRect == null) return;

        parentRect = promptRect.parent as RectTransform;
        rootCanvas = promptRect.GetComponentInParent<Canvas>();
    }

    private void ResetTextCache()
    {
        lastPromptText = null;
        hasCachedState = false;
    }

    private void SetVisible(bool visible)
    {
        if (promptRoot != null && promptRoot.activeSelf != visible)
            promptRoot.SetActive(visible);
    }
}