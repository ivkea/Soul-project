using System;
using UnityEngine;

public class PlayerOilSystem : MonoBehaviour
{
    [SerializeField] private float maxOil = 100f;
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

        ConsumeOil(passiveDrainPerSecond * Time.deltaTime);
    }

    public void SetDraining(bool active) => isDraining = active;

    public void RefillFull()
    {
        currentOil = maxOil;
        isDepleted = false;
        OnOilChanged?.Invoke(currentOil, maxOil);
    }

    public void TakeDamage(float oilLoss)
    {
        if (oilLoss <= 0f || isDepleted || !isDraining) return;

        ConsumeOil(oilLoss);
        OnDamageTaken?.Invoke(oilLoss);
        Debug.Log($"[Масло] Получен удар, осталось {currentOil:F1}/{maxOil}");
    }

    private void ConsumeOil(float amount)
    {
        currentOil = Mathf.Max(0f, currentOil - amount);
        OnOilChanged?.Invoke(currentOil, maxOil);

        if (currentOil <= 0f && !isDepleted)
        {
            isDepleted = true;
            isDraining = false;
            OnOilDepleted?.Invoke();
        }
    }
}