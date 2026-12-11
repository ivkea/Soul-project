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

    public bool CanAfford(int amount) => CurrentBalance >= amount;

    public bool TrySpend(int amount)
    {
        if (!CanAfford(amount)) return false;

        CurrentBalance -= amount;
        OnBalanceChanged?.Invoke(CurrentBalance);
        return true;
    }

    public void AddCurrency(int amount)
    {
        CurrentBalance += amount;
        OnBalanceChanged?.Invoke(CurrentBalance);
    }
}