using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class PlayerLanternController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private MovementLockController movementLock;
    [SerializeField] private PlayerOilSystem playerOil;
    [SerializeField] private UpgradeTreeManager treeManager;
    [SerializeField] private Light2D lanternLight;

    [Header("Ввод (Input System)")]
    [Tooltip("Переключение приглушённого фитиля для стелса (например, F).")]
    [SerializeField] private InputActionReference toggleDimAction;
    [Tooltip("Удержание — поднять фонарь / раздуть пламя для выжигания Корня (например, ПКМ).")]
    [SerializeField] private InputActionReference flareAction;

    [Header("Обычный режим (Normal)")]
    [Min(0.5f)]
    [SerializeField] private float normalOuterRadius = 5f;
    [Min(0f)]
    [SerializeField] private float normalInnerRadius = 1.2f;
    [Min(0f)]
    [SerializeField] private float normalIntensity = 1.15f;
    [Min(0f)]
    [Tooltip("Скорость выжигания Корня в обычном режиме (0 = выжигать можно только при зажатой ПКМ).")]
    [SerializeField] private float normalBurnPower = 0.45f;

    [Header("Приглушённый фитиль (Dimmed / Стелс)")]
    [Min(0.2f)]
    [SerializeField] private float dimmedOuterRadius = 1.8f;
    [Min(0f)]
    [SerializeField] private float dimmedInnerRadius = 0.35f;
    [Min(0f)]
    [SerializeField] private float dimmedIntensity = 0.45f;

    [Header("Раздутое пламя (Flared / ПКМ)")]
    [Min(0.5f)]
    [SerializeField] private float flaredOuterRadius = 7f;
    [Min(0f)]
    [SerializeField] private float flaredInnerRadius = 2.2f;
    [Min(0f)]
    [SerializeField] private float flaredIntensity = 1.65f;
    [Min(0f)]
    [SerializeField] private float flaredBurnPower = 1.4f;
    [Min(0f)]
    [Tooltip("Дополнительный расход масла в секунду, пока игрок раздувает пламя.")]
    [SerializeField] private float flareExtraOilDrainPerSecond = 1.5f;

    [Header("Выжигание Корня (360°)")]
    [Range(0.3f, 1.2f)]
    [Tooltip("Доля от текущего внешнего радиуса света, внутри которой свет выжигает IBurnable.")]
    [SerializeField] private float burnRadiusFactor = 0.85f;
    [SerializeField] private LayerMask burnableLayerMask = ~0;
    [Tooltip("Слои непрозрачных стен, блокирующих свет выжигания (триггеры игнорируются автоматически).")]
    [SerializeField] private LayerMask obstacleLayerMask = 0;

    [Header("Дыхание керосинового пламени")]
    [Min(1f)]
    [SerializeField] private float transitionSpeed = 10f;
    [Min(0.5f)]
    [SerializeField] private float flameFlickerSpeed = 4.5f;
    [Range(0f, 0.25f)]
    [SerializeField] private float flameIntensityAmplitude = 0.06f;
    [Range(0f, 0.5f)]
    [SerializeField] private float flameRadiusAmplitude = 0.12f;

    [Header("Реакция на низкое масло")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float lowOilThreshold = 0.3f;
    [Range(0.2f, 1f)]
    [SerializeField] private float minLowOilMultiplier = 0.55f;
    [Range(0f, 0.4f)]
    [SerializeField] private float lowOilFlickerBoost = 0.22f;
    [Min(1f)]
    [SerializeField] private float lowOilFlickerSpeed = 13f;

    [Header("Отладка")]
    [SerializeField] private bool enabledInLobbyForDebug = false;

    private readonly Collider2D[] overlapBuffer = new Collider2D[16];
    private readonly RaycastHit2D[] losHitBuffer = new RaycastHit2D[1];
    private readonly HashSet<IBurnable> burnedThisFrame = new();

    private ContactFilter2D burnableFilter;
    private ContactFilter2D obstacleFilter;

    private bool isLanternEnabled;
    private bool isDimmed;
    private float smoothedOuterRadius;
    private float smoothedInnerRadius;
    private float smoothedIntensity;
    private float visionRadiusBonus;
    private float burnRangeBonus;
    private float flareEfficiencyBonus;
    private float pulseFlashTimer;
    private float pulseFlashDuration = 0.35f;

    public LanternMode CurrentMode { get; private set; } = LanternMode.Off;
    public float CurrentLightRadius { get; private set; }
    public Vector2 LanternOrigin => lanternLight != null ? (Vector2)lanternLight.transform.position : (Vector2)transform.position;
    public bool IsLanternEnabled => isLanternEnabled;
    public bool IsDimmed => isDimmed;
    public bool IsFlaring => CurrentMode == LanternMode.Flared;
    public bool HasOil => playerOil == null || playerOil.CurrentOil > 0f;

    public event Action<LanternMode> OnModeChanged;

    private void Awake()
    {
        RebuildFilters();
        isLanternEnabled = enabledInLobbyForDebug;
        ApplyModeImmediate();
    }

    private void OnEnable()
    {
        if (toggleDimAction != null && toggleDimAction.action != null)
        {
            toggleDimAction.action.Enable();
            toggleDimAction.action.performed += HandleToggleDimPerformed;
        }

        if (flareAction != null && flareAction.action != null)
            flareAction.action.Enable();

        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
        ApplyModeImmediate();
    }

    private void OnDisable()
    {
        if (toggleDimAction != null && toggleDimAction.action != null)
            toggleDimAction.action.performed -= HandleToggleDimPerformed;

        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
    }

    private void OnValidate()
    {
        normalOuterRadius = Mathf.Max(0.5f, normalOuterRadius);
        normalInnerRadius = Mathf.Clamp(normalInnerRadius, 0f, normalOuterRadius);
        dimmedOuterRadius = Mathf.Max(0.2f, dimmedOuterRadius);
        dimmedInnerRadius = Mathf.Clamp(dimmedInnerRadius, 0f, dimmedOuterRadius);
        flaredOuterRadius = Mathf.Max(0.5f, flaredOuterRadius);
        flaredInnerRadius = Mathf.Clamp(flaredInnerRadius, 0f, flaredOuterRadius);
        RebuildFilters();
    }

    private void Update()
    {
        var nextMode = ResolveDesiredMode();
        SetCurrentMode(nextMode);

        if (CurrentMode == LanternMode.Flared && flareExtraOilDrainPerSecond > 0f && playerOil != null)
        {
            var effectiveFlareDrain = flareExtraOilDrainPerSecond * Mathf.Max(0.1f, 1f - flareEfficiencyBonus);
            playerOil.ConsumeOil(effectiveFlareDrain * Time.deltaTime);
        }

        if (pulseFlashTimer > 0f)
            pulseFlashTimer = Mathf.Max(0f, pulseFlashTimer - Time.deltaTime);

        UpdateLightVisual(Time.deltaTime, instant: false);

        var burnPower = GetCurrentBurnPower();
        if (burnPower > 0f && CurrentLightRadius > 0.01f)
        {
            var effectiveBurnRadius = CurrentLightRadius * burnRadiusFactor * (1f + burnRangeBonus);
            BurnTargetsInRadius(effectiveBurnRadius, burnPower * Time.deltaTime);
        }
    }

    public void SetLanternEnabled(bool enabled, bool resetToNormal = true)
    {
        isLanternEnabled = enabled || enabledInLobbyForDebug;

        if (resetToNormal)
            isDimmed = false;

        ApplyModeImmediate();
    }

    public void SetDimmed(bool dimmed)
    {
        if (isDimmed == dimmed) return;
        isDimmed = dimmed;
    }

    public void TriggerPulseFlash(float duration = 0.35f)
    {
        pulseFlashDuration = Mathf.Max(0.05f, duration);
        pulseFlashTimer = pulseFlashDuration;
    }

    private void RefreshStatsFromTree()
    {
        visionRadiusBonus = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.VisionRadiusBonus))
            : 0f;

        burnRangeBonus = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.RootBurnRange))
            : 0f;

        flareEfficiencyBonus = treeManager != null
            ? Mathf.Max(0f, treeManager.GetTotalStatBonus(StatType.RootBurnOilCost))
            : 0f;
    }

    private void HandleToggleDimPerformed(InputAction.CallbackContext _)
    {
        if (!isLanternEnabled) return;
        if (movementLock != null && movementLock.IsLocked) return;

        isDimmed = !isDimmed;
    }

    private LanternMode ResolveDesiredMode()
    {
        if (!isLanternEnabled || !HasOil)
            return LanternMode.Off;

        var isLocked = movementLock != null && movementLock.IsLocked;
        var isFlareHeld = !isLocked && flareAction != null && flareAction.action != null && flareAction.action.IsPressed();

        if (isFlareHeld)
            return LanternMode.Flared;

        return isDimmed ? LanternMode.Dimmed : LanternMode.Normal;
    }

    private void SetCurrentMode(LanternMode nextMode)
    {
        if (CurrentMode == nextMode) return;

        CurrentMode = nextMode;
        OnModeChanged?.Invoke(CurrentMode);
    }

    private void ApplyModeImmediate()
    {
        var nextMode = ResolveDesiredMode();
        var changed = CurrentMode != nextMode;
        CurrentMode = nextMode;

        UpdateLightVisual(0f, instant: true);

        if (changed)
            OnModeChanged?.Invoke(CurrentMode);
    }

    private void UpdateLightVisual(float deltaTime, bool instant)
    {
        GetModeTargets(CurrentMode, out var targetOuter, out var targetInner, out var targetIntensity);

        if (instant)
        {
            smoothedOuterRadius = targetOuter;
            smoothedInnerRadius = targetInner;
            smoothedIntensity = targetIntensity;
        }
        else
        {
            var t = 1f - Mathf.Exp(-transitionSpeed * deltaTime);
            smoothedOuterRadius = Mathf.Lerp(smoothedOuterRadius, targetOuter, t);
            smoothedInnerRadius = Mathf.Lerp(smoothedInnerRadius, targetInner, t);
            smoothedIntensity = Mathf.Lerp(smoothedIntensity, targetIntensity, t);
        }

        var isLit = CurrentMode != LanternMode.Off;
        if (!isLit)
        {
            CurrentLightRadius = 0f;
            if (lanternLight != null && lanternLight.enabled)
                lanternLight.enabled = false;
            return;
        }

        EvaluateFlameModifiers(out var intensityMult, out var radiusOffset);

        var flashFactor = pulseFlashTimer > 0f && pulseFlashDuration > 0f
            ? pulseFlashTimer / pulseFlashDuration
            : 0f;

        var finalOuter = Mathf.Max(0.1f, smoothedOuterRadius + radiusOffset + flashFactor * 1.4f);
        var finalInner = Mathf.Clamp(smoothedInnerRadius + radiusOffset * 0.35f + flashFactor * 0.8f, 0f, finalOuter);
        var finalIntensity = Mathf.Max(0.05f, smoothedIntensity * intensityMult + flashFactor * 1.8f);

        CurrentLightRadius = finalOuter;

        if (lanternLight == null) return;

        if (!lanternLight.enabled)
            lanternLight.enabled = true;

        lanternLight.pointLightOuterRadius = finalOuter;
        lanternLight.pointLightInnerRadius = finalInner;
        lanternLight.intensity = finalIntensity;
    }

    private void GetModeTargets(LanternMode mode, out float outerRadius, out float innerRadius, out float intensity)
    {
        var visionMult = 1f + visionRadiusBonus;

        switch (mode)
        {
            case LanternMode.Dimmed:
                outerRadius = dimmedOuterRadius * visionMult;
                innerRadius = dimmedInnerRadius * visionMult;
                intensity = dimmedIntensity;
                break;
            case LanternMode.Normal:
                outerRadius = normalOuterRadius * visionMult;
                innerRadius = normalInnerRadius * visionMult;
                intensity = normalIntensity;
                break;
            case LanternMode.Flared:
                outerRadius = flaredOuterRadius * visionMult;
                innerRadius = flaredInnerRadius * visionMult;
                intensity = flaredIntensity;
                break;
            default:
                outerRadius = 0f;
                innerRadius = 0f;
                intensity = 0f;
                break;
        }
    }

    private void EvaluateFlameModifiers(out float intensityMultiplier, out float radiusOffset)
    {
        var gentleWave = (Mathf.PerlinNoise(Time.time * flameFlickerSpeed, 0.19f) - 0.5f) * 2f;
        var baseMult = 1f;
        var flickerAmp = flameIntensityAmplitude;

        if (playerOil != null && playerOil.NormalizedOil < lowOilThreshold)
        {
            var lowFactor = Mathf.Clamp01(playerOil.NormalizedOil / lowOilThreshold);
            baseMult = Mathf.Lerp(minLowOilMultiplier, 1f, lowFactor);
            var harshWave = (Mathf.PerlinNoise(Time.time * lowOilFlickerSpeed, 0.73f) - 0.5f) * 2f;
            flickerAmp += (1f - lowFactor) * lowOilFlickerBoost;
            gentleWave = Mathf.Lerp(harshWave, gentleWave, lowFactor);
        }

        intensityMultiplier = Mathf.Max(0.15f, baseMult + gentleWave * flickerAmp);
        radiusOffset = gentleWave * flameRadiusAmplitude * baseMult;
    }

    private float GetCurrentBurnPower()
    {
        return CurrentMode switch
        {
            LanternMode.Normal => normalBurnPower,
            LanternMode.Flared => flaredBurnPower * (1f + flareEfficiencyBonus),
            _ => 0f
        };
    }

    private void BurnTargetsInRadius(float radius, float burnAmount)
    {
        var origin = LanternOrigin;
        var hitCount = Physics2D.OverlapCircle(origin, radius, burnableFilter, overlapBuffer);
        if (hitCount <= 0) return;

        burnedThisFrame.Clear();
        var radiusSqr = radius * radius;

        for (var i = 0; i < hitCount; i++)
        {
            var col = overlapBuffer[i];
            if (col == null) continue;

            var burnable = col.GetComponentInParent<IBurnable>();
            if (burnable == null || !burnable.CanBeBurned || !burnedThisFrame.Add(burnable))
                continue;

            var targetPos = burnable.BurnTargetPosition;
            if ((targetPos - origin).sqrMagnitude > radiusSqr)
                continue;

            if (IsBlockedByWall(origin, targetPos, burnable))
                continue;

            burnable.ApplyLightBurn(burnAmount);
        }
    }

    private bool IsBlockedByWall(Vector2 origin, Vector2 targetPos, IBurnable targetBurnable)
    {
        if (obstacleLayerMask.value == 0) return false;

        var count = Physics2D.Linecast(origin, targetPos, obstacleFilter, losHitBuffer);
        if (count <= 0 || losHitBuffer[0].collider == null) return false;

        var hitBurnable = losHitBuffer[0].collider.GetComponentInParent<IBurnable>();
        return !ReferenceEquals(hitBurnable, targetBurnable);
    }

    private void RebuildFilters()
    {
        burnableFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true,
            layerMask = burnableLayerMask
        };

        obstacleFilter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true,
            layerMask = obstacleLayerMask
        };
    }

    private void OnDrawGizmosSelected()
    {
        var origin = LanternOrigin;
        var lightRadius = Application.isPlaying ? CurrentLightRadius : normalOuterRadius;
        var burnMult = Application.isPlaying ? 1f + burnRangeBonus : 1f;

        Gizmos.color = new Color(1f, 0.85f, 0.35f, 0.55f);
        Gizmos.DrawWireSphere(origin, lightRadius);

        Gizmos.color = new Color(1f, 0.52f, 0.15f, 0.75f);
        Gizmos.DrawWireSphere(origin, lightRadius * burnRadiusFactor * burnMult);
    }
}