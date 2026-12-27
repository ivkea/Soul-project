using System;
using UnityEngine;

public class PlayerOilSystem : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private UpgradeTreeManager treeManager;

    [Header("Базовые параметры")]
    [Min(1f)]
    [SerializeField] private float maxOil = 100f;
    [Min(0f)]
    [SerializeField] private float passiveDrainPerSecond = 1.5f;

    private float effectiveMaxOil;
    private float effectivePassiveDrain;
    private float damageReductionPercent;
    private float currentOil;
    private bool isDraining;
    private bool isDepleted;

    public float MaxOil => effectiveMaxOil;
    public float CurrentOil => currentOil;
    public float NormalizedOil => effectiveMaxOil > 0f ? currentOil / effectiveMaxOil : 0f;

    public bool IsDraining => isDraining;
    public bool CanRestoreOil => !isDepleted && currentOil < effectiveMaxOil - 0.01f;

    public event Action<float> OnOilRestored;
    public event Action<float, float> OnOilChanged;
    public event Action<float> OnDamageTaken;
    public event Action OnOilDepleted;

    private void Awake()
    {
        effectiveMaxOil = Mathf.Max(1f, maxOil);
        effectivePassiveDrain = Mathf.Max(0f, passiveDrainPerSecond);
        RefillFull();
    }

    private void OnEnable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated += RefreshStatsFromTree;

        RefreshStatsFromTree();
    }

    private void OnDisable()
    {
        if (treeManager != null)
            treeManager.OnStatsRecalculated -= RefreshStatsFromTree;
    }

    private void Update()
    {
        if (!isDraining || isDepleted) return;

        var drain = effectivePassiveDrain * Time.deltaTime;
        if (drain <= 0f) return;

        ApplyOilDelta(-drain, out var depletedNow);
        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    public void SetDraining(bool active)
    {
        if (active && isDepleted) return;
        isDraining = active;
    }

    public void RefillFull()
    {
        currentOil = effectiveMaxOil;
        isDepleted = false;
        OnOilChanged?.Invoke(currentOil, effectiveMaxOil);
    }

    public void TakeDamage(float oilLoss)
    {
        if (oilLoss <= 0f || isDepleted || !isDraining) return;

        var finalLoss = oilLoss * (1f - damageReductionPercent);
        ApplyOilDelta(-finalLoss, out var depletedNow);
        OnDamageTaken?.Invoke(finalLoss);
        Debug.Log($"[Масло] Получен удар (-{finalLoss:F1}), осталось {currentOil:F1}/{effectiveMaxOil}", this);

        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    public bool TryRestoreOil(float amount)
    {
        if (amount <= 0f || !CanRestoreOil) return false;

        var before = currentOil;
        ApplyOilDelta(amount, out _);

        var restored = currentOil - before;
        if (restored <= 0f) return false;

        OnOilRestored?.Invoke(restored);
        Debug.Log($"[Масло] Пополнено +{restored:F1} ({currentOil:F1}/{effectiveMaxOil})", this);
        return true;
    }

    public void ConsumeOil(float amount)
    {
        if (amount <= 0f || isDepleted || !isDraining) return;

        ApplyOilDelta(-amount, out var depletedNow);
        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    private void RefreshStatsFromTree()
    {
        var previousMax = effectiveMaxOil;

        var bonusMaxOil = treeManager != null ? treeManager.GetTotalStatBonus(StatType.MaxOil) : 0f;
        var drainReduction = treeManager != null ? treeManager.GetTotalStatBonus(StatType.OilDrainReduction) : 0f;
        var damageReduction = treeManager != null ? treeManager.GetTotalStatBonus(StatType.OilDamageReduction) : 0f;

        effectiveMaxOil = Mathf.Max(1f, maxOil + bonusMaxOil);
        effectivePassiveDrain = passiveDrainPerSecond * Mathf.Max(0.1f, 1f - drainReduction);
        damageReductionPercent = Mathf.Clamp(damageReduction, 0f, 0.9f);

        if (!isDraining && !isDepleted)
        {
            currentOil = effectiveMaxOil;
        }
        else
        {
            var delta = effectiveMaxOil - previousMax;
            currentOil = Mathf.Clamp(currentOil + Mathf.Max(0f, delta), 0f, effectiveMaxOil);
        }

        OnOilChanged?.Invoke(currentOil, effectiveMaxOil);
    }

    private void ApplyOilDelta(float delta, out bool depletedNow)
    {
        currentOil = Mathf.Clamp(currentOil + delta, 0f, effectiveMaxOil);
        depletedNow = currentOil <= 0f && !isDepleted;

        if (depletedNow)
        {
            isDepleted = true;
            isDraining = false;
        }

        OnOilChanged?.Invoke(currentOil, effectiveMaxOil);
    }
}