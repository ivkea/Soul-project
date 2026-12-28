using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class BeamSegmentUI : MonoBehaviour
{
    [Header("Слои луча")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image glowImage;
    [SerializeField] private Image lineImage;
    [SerializeField] private Image coreImage;
    [SerializeField] private Image startCapImage;
    [SerializeField] private Image endCapImage;

    [Header("Подпись интенсивности")]
    [SerializeField] private RectTransform powerBadgeRect;
    [SerializeField] private TMP_Text powerText;

    [Header("Пропорции и цвета")]
    [Min(1f)]
    [SerializeField] private float glowWidthMultiplier = 2.9f;
    [Range(0.1f, 1f)]
    [SerializeField] private float glowAlphaMultiplier = 0.42f;
    [Range(0.15f, 0.8f)]
    [SerializeField] private float coreWidthMultiplier = 0.36f;
    [Min(0.5f)]
    [SerializeField] private float capSizeMultiplier = 2.0f;
    [Min(20f)]
    [SerializeField] private float minSegmentLengthForLabel = 62f;
    [Min(4f)]
    [SerializeField] private float labelPerpendicularOffset = 18f;
    [SerializeField] private Color normalPowerTextColor = new(0.95f, 0.90f, 0.80f, 1f);
    [SerializeField] private Color boostedPowerTextColor = new(1f, 0.86f, 0.42f, 1f);
    [SerializeField] private Color weakPowerTextColor = new(0.78f, 0.74f, 0.66f, 1f);

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        lineImage = GetComponent<Image>();

        if (lineImage != null)
            lineImage.raycastTarget = false;
    }

    public void Setup(
        Vector2 start,
        Vector2 end,
        float thickness,
        Color color,
        float power = 0f,
        bool isActiveScheme = false,
        bool showPowerLabel = false)
    {
        var delta = end - start;
        var length = delta.magnitude;
        var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        var powerScale = power > 0f
            ? Mathf.Clamp(Mathf.Sqrt(power / 100f), 0.78f, 1.38f)
            : 1f;
        var effectiveThickness = Mathf.Max(2f, thickness * powerScale);

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = (start + end) * 0.5f;
            rectTransform.sizeDelta = new Vector2(length, effectiveThickness);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            rectTransform.localScale = Vector3.one;
        }

        var boostFactor = power > 100f ? Mathf.Clamp01((power - 100f) / 150f) : 0f;
        var mainColor = Color.Lerp(color, new Color(1f, 0.97f, 0.78f, color.a), boostFactor * 0.45f);

        if (lineImage != null)
        {
            lineImage.color = mainColor;
            if (lineImage.rectTransform != rectTransform)
                lineImage.rectTransform.sizeDelta = new Vector2(length, effectiveThickness);
        }

        if (glowImage != null)
        {
            var glowColor = mainColor;
            glowColor.a = color.a * glowAlphaMultiplier * (isActiveScheme ? 1.15f : 0.85f);
            glowImage.color = glowColor;
            glowImage.rectTransform.sizeDelta = new Vector2(
                length + effectiveThickness * 1.4f,
                effectiveThickness * glowWidthMultiplier);
        }

        if (coreImage != null)
        {
            coreImage.color = new Color(1f, 0.99f, 0.92f, color.a * (isActiveScheme ? 0.95f : 0.75f));
            coreImage.rectTransform.sizeDelta = new Vector2(
                length,
                Mathf.Max(2f, effectiveThickness * coreWidthMultiplier));
        }

        var capSize = effectiveThickness * capSizeMultiplier;
        var capColor = new Color(1f, 0.96f, 0.78f, color.a * (isActiveScheme ? 0.88f : 0.68f));

        if (startCapImage != null)
        {
            startCapImage.color = capColor;
            startCapImage.rectTransform.anchoredPosition = new Vector2(-length * 0.5f, 0f);
            startCapImage.rectTransform.sizeDelta = new Vector2(capSize, capSize);
        }

        if (endCapImage != null)
        {
            endCapImage.color = capColor;
            endCapImage.rectTransform.anchoredPosition = new Vector2(length * 0.5f, 0f);
            endCapImage.rectTransform.sizeDelta = new Vector2(capSize, capSize);
        }

        UpdatePowerBadge(length, angle, effectiveThickness, power, showPowerLabel);
    }

    private void UpdatePowerBadge(
        float length,
        float angle,
        float effectiveThickness,
        float power,
        bool showPowerLabel)
    {
        if (powerBadgeRect == null) return;

        var visible = showPowerLabel && power > 0.5f && length >= minSegmentLengthForLabel;
        if (powerBadgeRect.gameObject.activeSelf != visible)
            powerBadgeRect.gameObject.SetActive(visible);

        if (!visible) return;

        //смещаем плашку по нормали в верхнюю полуплоскость и держим текст строго горизонтально
        var localYSign = Mathf.Cos(angle * Mathf.Deg2Rad) >= -0.01f ? 1f : -1f;
        powerBadgeRect.anchoredPosition = new Vector2(
            0f,
            localYSign * (effectiveThickness * 0.5f + labelPerpendicularOffset));
        powerBadgeRect.localRotation = Quaternion.Euler(0f, 0f, -angle);
        powerBadgeRect.localScale = Vector3.one;

        if (powerText == null) return;

        var rounded = Mathf.RoundToInt(power);
        powerText.text = rounded.ToString();

        if (rounded > 105)
            powerText.color = boostedPowerTextColor;
        else if (rounded < 50)
            powerText.color = weakPowerTextColor;
        else
            powerText.color = normalPowerTextColor;
    }
}