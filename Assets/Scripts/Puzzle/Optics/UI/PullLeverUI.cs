using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class PullLeverUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Компоненты")]
    [SerializeField] private Slider leverSlider;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text statusLabel;

    [Header("Параметры срабатывания")]
    [Range(0.75f, 1f)]
    [SerializeField] private float commitThreshold = 0.95f;
    [Min(0.05f)]
    [SerializeField] private float springReturnDuration = 0.18f;

    [Header("Визуал")]
    [Range(0.2f, 1f)]
    [SerializeField] private float disabledAlpha = 0.45f;
    [SerializeField] private Color idleFillColor = new(0.7f, 0.55f, 0.2f, 1f);
    [SerializeField] private Color readyFillColor = new(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private string activeSchemeText = "Схема активна";
    [SerializeField] private string pullToCommitText = "Потяните вниз для запуска";
    [SerializeField] private string releaseToCommitText = "Отпустите для запуска";

    private Coroutine springCoroutine;
    private bool isPointerDown;

    public event Action OnLeverPulled;

    private void Reset()
    {
        leverSlider = GetComponent<Slider>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Awake()
    {
        if (leverSlider == null)
            leverSlider = GetComponent<Slider>();

        if (leverSlider != null)
        {
            leverSlider.minValue = 0f;
            leverSlider.maxValue = 1f;
            leverSlider.wholeNumbers = false;
            leverSlider.SetValueWithoutNotify(0f);
        }

        UpdateVisuals(0f);
    }

    private void OnEnable()
    {
        if (leverSlider != null)
            leverSlider.onValueChanged.AddListener(HandleSliderValueChanged);
    }

    private void OnDisable()
    {
        if (leverSlider != null)
            leverSlider.onValueChanged.RemoveListener(HandleSliderValueChanged);

        StopSpringReturn();
        isPointerDown = false;

        if (leverSlider != null)
            leverSlider.SetValueWithoutNotify(0f);

        UpdateVisuals(0f);
    }

    public void SetInteractable(bool interactable)
    {
        if (leverSlider != null)
            leverSlider.interactable = interactable;

        if (canvasGroup != null)
            canvasGroup.alpha = interactable ? 1f : disabledAlpha;

        UpdateVisuals(leverSlider != null ? leverSlider.value : 0f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (leverSlider == null || !leverSlider.interactable) return;

        isPointerDown = true;
        StopSpringReturn();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPointerDown || leverSlider == null) return;

        isPointerDown = false;
        var shouldCommit = leverSlider.interactable && leverSlider.value >= commitThreshold;

        StartSpringReturn();

        if (shouldCommit)
            OnLeverPulled?.Invoke();
    }

    private void HandleSliderValueChanged(float value)
    {
        UpdateVisuals(value);
    }

    private void UpdateVisuals(float value)
    {
        var isInteractable = leverSlider != null && leverSlider.interactable;
        var isReady = isInteractable && value >= commitThreshold;

        if (fillImage != null)
            fillImage.color = isReady ? readyFillColor : Color.Lerp(idleFillColor, readyFillColor, value * 0.75f);

        if (statusLabel != null)
        {
            if (!isInteractable)
                statusLabel.text = activeSchemeText;
            else
                statusLabel.text = isReady ? releaseToCommitText : pullToCommitText;
        }
    }

    private void StartSpringReturn()
    {
        StopSpringReturn();

        if (!gameObject.activeInHierarchy || leverSlider == null)
        {
            if (leverSlider != null)
                leverSlider.SetValueWithoutNotify(0f);

            UpdateVisuals(0f);
            return;
        }

        springCoroutine = StartCoroutine(SpringReturnRoutine());
    }

    private void StopSpringReturn()
    {
        if (springCoroutine == null) return;

        StopCoroutine(springCoroutine);
        springCoroutine = null;
    }

    private IEnumerator SpringReturnRoutine()
    {
        var startValue = leverSlider.value;
        var elapsed = 0f;

        while (elapsed < springReturnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(elapsed / springReturnDuration);
            var eased = 1f - (1f - t) * (1f - t);
            var nextValue = Mathf.Lerp(startValue, 0f, eased);

            leverSlider.SetValueWithoutNotify(nextValue);
            UpdateVisuals(nextValue);
            yield return null;
        }

        leverSlider.SetValueWithoutNotify(0f);
        UpdateVisuals(0f);
        springCoroutine = null;
    }
}