using System;
using UnityEngine;

public class PlayerOilSystem : MonoBehaviour
{
    [Min(1f)]
    [SerializeField] private float maxOil = 100f;
    [Min(0f)]
    [SerializeField] private float passiveDrainPerSecond = 1.5f;

    private float currentOil;
    private bool isDraining;
    private bool isDepleted;

    // [INDROWSE-20] 11, 12, 15, 45. Ёмкость, выжигание, флакон.
    private UpgradeTreeManager upgrades;
    private float capacityBonus;
    public float MaxOil => maxOil + capacityBonus;
    public float CurrentOil => currentOil;
    public float NormalizedOil => MaxOil > 0f ? currentOil / MaxOil : 0f;
    public bool CanRefill => !isDepleted && currentOil < MaxOil;
    public bool CanBurn => isDraining && !isDepleted;

    public void BindUpgrades(UpgradeTreeManager tree)
    {
        if (upgrades != null) upgrades.OnStatsRecalculated -= RefreshCapacity;
        upgrades = tree;
        RefreshCapacity();
        if (upgrades != null && isActiveAndEnabled)
            upgrades.OnStatsRecalculated += RefreshCapacity;
    }

    private void OnEnable() => BindUpgrades(upgrades);

    private void OnDisable()
    {
        if (upgrades != null) upgrades.OnStatsRecalculated -= RefreshCapacity;
    }

    private void RefreshCapacity()
    {
        var oldMax = MaxOil;
        capacityBonus = upgrades.Bonus(StatType.OilCapacity);
        if (Mathf.Approximately(MaxOil, oldMax)) return;

        // На острове полный фонарь остаётся полным. В вылазке не выдаём бесплатное лечение.
        currentOil = !isDraining && !isDepleted && currentOil >= oldMax
            ? MaxOil : Mathf.Min(currentOil, MaxOil);
        OnOilChanged?.Invoke(currentOil, MaxOil);
    }

    public bool TryUseOilFlask()
    {
        if (!CanRefill) return false;
        ApplyOilDelta(10f + upgrades.Bonus(StatType.FlaskOilBonus), out _);
        return true;
    }

    public bool TrySpendForRoot(float amount)
    {
        if (!CanBurn || amount < 0f) return false;
        if (amount == 0f) return true;
        ApplyOilDelta(-amount, out var depletedNow);
        if (depletedNow) OnOilDepleted?.Invoke();
        // При поражении цикл сразу заполняет масло в лобби.
        return !depletedNow;
    }
    // [/INDROWSE-20]

    public event Action<float, float> OnOilChanged;
    public event Action<float> OnDamageTaken;
    public event Action OnOilDepleted;

    private void Awake()
    {
        RefillFull();
    }

    private void Update()
    {
        if (!isDraining || isDepleted) return;

        // [INDROWSE-20] 13. Только фоновый расход.
        var drain = passiveDrainPerSecond * Time.deltaTime
            * (1f - Mathf.Clamp01(upgrades.Bonus(StatType.PassiveDrainReduction)));
        // [/INDROWSE-20]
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
        // [INDROWSE-20]
        currentOil = MaxOil;
        // [/INDROWSE-20]
        isDepleted = false;
        // [INDROWSE-20]
        OnOilChanged?.Invoke(currentOil, MaxOil);
        // [/INDROWSE-20]
    }

    public void TakeDamage(float oilLoss)
    {
        if (oilLoss <= 0f || isDepleted || !isDraining) return;

        // [INDROWSE-20] 14. Только прямой удар.
        oilLoss *= 1f - Mathf.Clamp01(upgrades.Bonus(StatType.HitOilLossReduction));
        if (oilLoss <= 0f) return;
        // [/INDROWSE-20]

        ApplyOilDelta(-oilLoss, out var depletedNow);
        OnDamageTaken?.Invoke(oilLoss);
        // [INDROWSE-20]
        Debug.Log($"[Масло] Получен удар, осталось {currentOil:F1}/{MaxOil}", this);
        // [/INDROWSE-20]

        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    private void ApplyOilDelta(float delta, out bool depletedNow)
    {
        // [INDROWSE-20]
        currentOil = Mathf.Clamp(currentOil + delta, 0f, MaxOil);
        // [/INDROWSE-20]
        depletedNow = currentOil <= 0f && !isDepleted;

        if (depletedNow)
        {
            isDepleted = true;
            isDraining = false;
        }

        // [INDROWSE-20]
        OnOilChanged?.Invoke(currentOil, MaxOil);
        // [/INDROWSE-20]
    }
}