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
    [SerializeField] private Vector2 screenOffset = new(0f, 24f);
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color lockedColor = new(0.8f, 0.55f, 0.55f, 1f);

    private IInteractable currentTarget;

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        SetVisible(false);
    }

    private void OnEnable()
    {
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
        if (promptText.text != nextText)
            promptText.text = nextText;

        promptText.color = currentTarget.CanInteract ? activeColor : lockedColor;
    }

    private void UpdateScreenPosition()
    {
        if (promptRect == null || currentTarget == null || worldCamera == null) return;

        var anchor = currentTarget.PromptAnchor;
        if (anchor == null) return;

        var screenPoint = worldCamera.WorldToScreenPoint(anchor.position);
        promptRect.position = new Vector3(
            screenPoint.x + screenOffset.x,
            screenPoint.y + screenOffset.y,
            0f);
    }

    private void SetVisible(bool visible)
    {
        if (promptRoot != null && promptRoot.activeSelf != visible)
            promptRoot.SetActive(visible);
    }
}