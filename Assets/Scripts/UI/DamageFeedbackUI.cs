using UnityEngine;
using UnityEngine.UI;

public class DamageFeedbackUI : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private Image overlayImage;

    [Header("Вспышка при ударе")]
    [SerializeField] private Color damageColor = new(0.82f, 0.08f, 0.08f, 1f);
    [Min(0.5f)]
    [Tooltip("Минимальная разовая потеря масла, считающаяся ударом (отсекает пассивный расход).")]
    [SerializeField] private float damageDropThreshold = 3f;
    [Range(0f, 0.8f)]
    [SerializeField] private float hitFlashAlpha = 0.42f;
    [Min(0.5f)]
    [SerializeField] private float flashFadeSpeed = 1.6f;

    [Header("Пульсация при низком масле")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float lowOilThreshold = 0.3f;
    [Range(0f, 0.5f)]
    [SerializeField] private float lowOilMaxAlpha = 0.24f;
    [Min(0.5f)]
    [SerializeField] private float pulseSpeed = 3.5f;

    private bool isInNightmare;
    private bool hasLastOil;
    private float lastOil;
    private float normalizedOil = 1f;
    private float flashAlpha;

    private void Awake()
    {
        if (overlayImage != null)
        {
            overlayImage.raycastTarget = false;
            SetOverlayAlpha(0f);
        }
    }

    private void OnEnable()
    {
        if (playerOil != null)
        {
            lastOil = playerOil.CurrentOil;
            normalizedOil = playerOil.NormalizedOil;
            hasLastOil = true;
            playerOil.OnOilChanged += HandleOilChanged;
        }

        if (loopManager != null)
        {
            isInNightmare = loopManager.IsInNightmare;
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
        }
    }

    private void OnDisable()
    {
        if (playerOil != null)
            playerOil.OnOilChanged -= HandleOilChanged;

        if (loopManager != null)
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;

        SetOverlayAlpha(0f);
    }

    private void Update()
    {
        if (overlayImage == null) return;

        if (flashAlpha > 0f)
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashFadeSpeed * Time.unscaledDeltaTime);

        var lowOilAlpha = 0f;
        if (isInNightmare && normalizedOil > 0f && normalizedOil <= lowOilThreshold)
        {
            var severity = 1f - (normalizedOil / lowOilThreshold);
            var pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
            lowOilAlpha = lowOilMaxAlpha * severity * pulse;
        }

        SetOverlayAlpha(Mathf.Max(flashAlpha, lowOilAlpha));
    }

    private void HandleNightmareStateChanged(bool inNightmare)
    {
        isInNightmare = inNightmare;
        hasLastOil = false;

        if (!inNightmare)
        {
            flashAlpha = 0f;
            SetOverlayAlpha(0f);
        }
    }

    private void HandleOilChanged(float current, float max)
    {
        normalizedOil = max > 0f ? current / max : 0f;

        if (isInNightmare && hasLastOil && (lastOil - current) >= damageDropThreshold)
            flashAlpha = hitFlashAlpha;

        lastOil = current;
        hasLastOil = true;
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (overlayImage == null) return;

        var c = damageColor;
        c.a = alpha;
        overlayImage.color = c;
        overlayImage.enabled = alpha > 0.002f;
    }
}