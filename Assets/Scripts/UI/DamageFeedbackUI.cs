using UnityEngine;
using UnityEngine.UI;

public class DamageFeedbackUI : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private NightmareLoopManager loopManager;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private Image overlayImage;
    [Tooltip("Опционально: отдельный Image-виньетка для волны Шестого чувства. Если пусто — использует overlayImage.")]
    [SerializeField] private Image sixthSenseOverlayImage;

    [Header("Вспышка при ударе")]
    [SerializeField] private Color damageColor = new(0.82f, 0.08f, 0.08f, 1f);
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

    [Header("Шестое чувство (узел 36)")]
    [SerializeField] private Color sixthSenseColor = new(0.95f, 0.14f, 0.18f, 1f);
    [Range(0f, 0.8f)]
    [SerializeField] private float sixthSensePeakAlpha = 0.52f;
    [Min(0.2f)]
    [SerializeField] private float sixthSenseWaveDuration = 0.9f;
    [Min(0f)]
    [SerializeField] private float sixthSenseCooldown = 1.8f;

    private bool isInNightmare;
    private bool hasSixthSense;
    private float normalizedOil = 1f;
    private float flashAlpha;
    private float sixthSenseTimer;
    private float sixthSenseCooldownTimer;

    private void Reset()
    {
        overlayImage = GetComponent<Image>();
    }

    private void Awake()
    {
        if (overlayImage != null)
        {
            overlayImage.raycastTarget = false;
            SetImageAlpha(overlayImage, damageColor, 0f);
        }

        if (sixthSenseOverlayImage != null)
        {
            sixthSenseOverlayImage.raycastTarget = false;
            SetImageAlpha(sixthSenseOverlayImage, sixthSenseColor, 0f);
        }
    }

    private void OnEnable()
    {
        if (playerOil != null)
        {
            normalizedOil = playerOil.NormalizedOil;
            playerOil.OnOilChanged += HandleOilChanged;
            playerOil.OnDamageTaken += HandleDamageTaken;
        }

        if (loopManager != null)
        {
            isInNightmare = loopManager.IsInNightmare;
            loopManager.OnNightmareStateChanged += HandleNightmareStateChanged;
            loopManager.OnChaseStateChanged += HandleChaseStateChanged;
        }

        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    private void OnDisable()
    {
        if (playerOil != null)
        {
            playerOil.OnOilChanged -= HandleOilChanged;
            playerOil.OnDamageTaken -= HandleDamageTaken;
        }

        if (loopManager != null)
        {
            loopManager.OnNightmareStateChanged -= HandleNightmareStateChanged;
            loopManager.OnChaseStateChanged -= HandleChaseStateChanged;
        }

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;

        SetImageAlpha(overlayImage, damageColor, 0f);
        SetImageAlpha(sixthSenseOverlayImage, sixthSenseColor, 0f);
    }

    private void Update()
    {
        var dt = Time.unscaledDeltaTime;

        if (flashAlpha > 0f)
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashFadeSpeed * dt);

        if (sixthSenseCooldownTimer > 0f)
            sixthSenseCooldownTimer = Mathf.Max(0f, sixthSenseCooldownTimer - dt);

        var sixthSenseAlpha = 0f;
        if (sixthSenseTimer > 0f)
        {
            sixthSenseTimer = Mathf.Max(0f, sixthSenseTimer - dt);
            var progress = 1f - (sixthSenseTimer / sixthSenseWaveDuration);
            var envelope = Mathf.Sin(progress * Mathf.PI);
            var wavePulse = 0.7f + 0.3f * Mathf.Sin(progress * Mathf.PI * 3f);
            sixthSenseAlpha = sixthSensePeakAlpha * envelope * wavePulse;
        }

        var lowOilAlpha = 0f;
        if (isInNightmare && normalizedOil > 0f && normalizedOil <= lowOilThreshold)
        {
            var severity = 1f - (normalizedOil / lowOilThreshold);
            var pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
            lowOilAlpha = lowOilMaxAlpha * severity * pulse;
        }

        if (sixthSenseOverlayImage != null)
        {
            SetImageAlpha(overlayImage, damageColor, Mathf.Max(flashAlpha, lowOilAlpha));
            SetImageAlpha(sixthSenseOverlayImage, sixthSenseColor, sixthSenseAlpha);
        }
        else
        {
            var combinedAlpha = Mathf.Max(Mathf.Max(flashAlpha, lowOilAlpha), sixthSenseAlpha);
            var targetColor = sixthSenseAlpha > Mathf.Max(flashAlpha, lowOilAlpha) ? sixthSenseColor : damageColor;
            SetImageAlpha(overlayImage, targetColor, combinedAlpha);
        }
    }

    private void RefreshStatsFromTree()
    {
        hasSixthSense = treeManager != null && treeManager.HasStatFlag(StatType.SixthSense);
    }

    private void HandleNightmareStateChanged(bool inNightmare)
    {
        isInNightmare = inNightmare;

        if (!inNightmare)
        {
            flashAlpha = 0f;
            sixthSenseTimer = 0f;
            sixthSenseCooldownTimer = 0f;
            SetImageAlpha(overlayImage, damageColor, 0f);
            SetImageAlpha(sixthSenseOverlayImage, sixthSenseColor, 0f);
        }
    }

    private void HandleChaseStateChanged(bool isChasing)
    {
        if (!isChasing || !isInNightmare || !hasSixthSense || sixthSenseCooldownTimer > 0f)
            return;

        sixthSenseTimer = sixthSenseWaveDuration;
        sixthSenseCooldownTimer = sixthSenseCooldown;
    }

    private void HandleOilChanged(float current, float max)
    {
        normalizedOil = max > 0f ? current / max : 0f;
    }

    private void HandleDamageTaken(float damage)
    {
        if (!isInNightmare || damage <= 0f) return;
        flashAlpha = hitFlashAlpha;
    }

    private static void SetImageAlpha(Image target, Color baseColor, float alpha)
    {
        if (target == null) return;

        var c = baseColor;
        c.a = alpha;
        target.color = c;
        target.enabled = alpha > 0.002f;
    }
}