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
    [SerializeField] private Color condenserIdleColor = new(0.24f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color condenserPoweredColor = new(0.92f, 0.74f, 0.32f, 1f);
    public string TargetId { get; private set; }
    public string DisplayName { get; private set; }
    public OuterTargetType TargetType { get; private set; }
    public float RequiredPower { get; private set; }
    public float MaxPowerCapacity { get; private set; }
    public float HitRadius { get; private set; }
    public bool IsPowered { get; private set; }
    public float ReceivedPower { get; private set; }
    public Vector2 BoardLocalPosition => rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;

    private void Reset()
    {
        rectTransform = GetComponent<RectTransform>();
        backgroundImage = GetComponent<Image>();
    }

    public void Initialize(TargetZone target, Vector2 localPosition, float hitRadius)
    {
        TargetId = target.TargetId;
        DisplayName = target.DisplayName;
        TargetType = target.TargetType;
        HitRadius = hitRadius;
        RequiredPower = target.RequiredPower;
        MaxPowerCapacity = target.MaxPowerCapacity;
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
                OuterTargetType.LightCondenser => IsPowered ? condenserPoweredColor : condenserIdleColor,
                _ => nightmareIdleColor
            };
        }

        if (powerText == null) return;

        if (TargetType == OuterTargetType.LightCondenser && MaxPowerCapacity > 0f && IsPowered)
        {
            var clamped = Mathf.Min(ReceivedPower, MaxPowerCapacity);
            powerText.text = $"{Mathf.RoundToInt(clamped)}/{Mathf.RoundToInt(MaxPowerCapacity)}";
        }
        else
        {
            powerText.text = $"{Mathf.RoundToInt(ReceivedPower)}/{Mathf.RoundToInt(RequiredPower)}";
        }
    }
}