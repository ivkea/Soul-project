using System;
using System.Collections.Generic;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    [Header("Стартовые балансы")]
    [Min(0)]
    [SerializeField] private int startingSleepAmber = 100;
    [Min(0)]
    [SerializeField] private int startingPureLight = 0;

    private readonly Dictionary<CurrencyType, int> balances = new();
    private bool isInitialized;

    public event Action<CurrencyType, int> OnBalanceChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public int GetBalance(CurrencyType type)
    {
        EnsureInitialized();
        return balances.TryGetValue(type, out var value) ? value : 0;
    }

    public bool CanAfford(CurrencyType type, int amount)
    {
        if (amount < 0) return false;
        return GetBalance(type) >= amount;
    }

    public bool TrySpend(CurrencyType type, int amount)
    {
        if (amount < 0) return false;
        if (amount == 0) return true;

        EnsureInitialized();
        var current = GetBalance(type);
        if (current < amount) return false;

        var next = current - amount;
        balances[type] = next;
        OnBalanceChanged?.Invoke(type, next);
        return true;
    }

    public void AddCurrency(CurrencyType type, int amount)
    {
        if (amount <= 0) return;

        EnsureInitialized();
        var next = GetBalance(type) + amount;
        balances[type] = next;
        OnBalanceChanged?.Invoke(type, next);
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;

        balances[CurrencyType.SleepAmber] = Mathf.Max(0, startingSleepAmber);
        balances[CurrencyType.PureLight] = Mathf.Max(0, startingPureLight);
        isInitialized = true;
    }
}