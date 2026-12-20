using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class OuterTargetNodeUI : MonoBehaviour
{
    [Header("Компоненты узла")]
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private TMP_Text powerText;

    [Header("Цвета состояний")]
    [SerializeField] private Color nightmareIdleColor = new(0.55f, 0.22f, 0.65f, 1f);
    [SerializeField] private Color nightmarePoweredColor = new(0.88f, 0.35f, 1f, 1f);

    public string TargetId { get; private set; }
    public string DisplayName { get; private set; }
    public OuterTargetType TargetType { get; private set; }
    public float RequiredPower { get; private set; }
    public float HitRadius { get; private set; }
    public bool IsPowered { get; private set; }
    public float ReceivedPower { get; private set; }
    public Vector2 BoardLocalPosition => rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        backgroundImage = GetComponent<Image>();
    }

    public void Initialize(OuterTargetConfig config, Vector2 localPosition, float hitRadius, float requiredPower)
    {
        TargetId = config.TargetId;
        DisplayName = config.DisplayName;
        TargetType = config.TargetType;
        HitRadius = hitRadius;
        RequiredPower = requiredPower;
        ReceivedPower = 0f;
        IsPowered = false;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = localPosition;
            rectTransform.sizeDelta = Vector2.one * (hitRadius * 2f);
            rectTransform.localScale = Vector3.one;
        }

        if (labelText != null)
            labelText.text = DisplayName;

        ApplyVisuals();
    }

    public void SetPowerState(float receivedPower)
    {
        ReceivedPower = Mathf.Max(0f, receivedPower);
        IsPowered = ReceivedPower >= RequiredPower;
        ApplyVisuals();
    }

    private void ApplyVisuals()
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = TargetType switch
            {
                OuterTargetType.Nightmare => IsPowered ? nightmarePoweredColor : nightmareIdleColor,
                _ => nightmareIdleColor
            };
        }

        if (powerText != null)
            powerText.text = $"{Mathf.RoundToInt(ReceivedPower)}/{Mathf.RoundToInt(RequiredPower)}";
    }
}