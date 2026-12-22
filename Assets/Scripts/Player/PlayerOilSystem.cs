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

    public float MaxOil => maxOil;
    public float CurrentOil => currentOil;
    public float NormalizedOil => maxOil > 0f ? currentOil / maxOil : 0f;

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

        var drain = passiveDrainPerSecond * Time.deltaTime;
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
        currentOil = maxOil;
        isDepleted = false;
        OnOilChanged?.Invoke(currentOil, maxOil);
    }

    public void TakeDamage(float oilLoss)
    {
        if (oilLoss <= 0f || isDepleted || !isDraining) return;

        ApplyOilDelta(-oilLoss, out var depletedNow);
        OnDamageTaken?.Invoke(oilLoss);
        Debug.Log($"[Масло] Получен удар, осталось {currentOil:F1}/{maxOil}", this);

        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    public void ConsumeOil(float amount)
    {
        if (amount <= 0f || isDepleted || !isDraining) return;

        ApplyOilDelta(-amount, out var depletedNow);
        if (depletedNow)
            OnOilDepleted?.Invoke();
    }

    private void ApplyOilDelta(float delta, out bool depletedNow)
    {
        currentOil = Mathf.Clamp(currentOil + delta, 0f, maxOil);
        depletedNow = currentOil <= 0f && !isDepleted;

        if (depletedNow)
        {
            isDepleted = true;
            isDraining = false;
        }

        OnOilChanged?.Invoke(currentOil, maxOil);
    }
}