using System;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    [SerializeField] private int startingCurrency = 100;

    public int CurrentBalance { get; private set; }
    public event Action<int> OnBalanceChanged;

    private void Awake()
    {
        CurrentBalance = startingCurrency;
    }

    public bool CanAfford(int amount) => amount >= 0 && CurrentBalance >= amount;

    public bool TrySpend(int amount)
    {
        if (amount < 0 || CurrentBalance < amount) return false;
        if (amount == 0) return true;

        CurrentBalance -= amount;
        OnBalanceChanged?.Invoke(CurrentBalance);
        return true;
    }

    public void AddCurrency(int amount)
    {
        if (amount <= 0) return;

        CurrentBalance += amount;
        OnBalanceChanged?.Invoke(CurrentBalance);
    }
}