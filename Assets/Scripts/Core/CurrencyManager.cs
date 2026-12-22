using System;
using System.Collections.Generic;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    private const string SaveKey = "CurrencyBalances_Save";
    private const int CurrentSaveVersion = 1;

    [Header("Сохранение (опционально)")]
    [SerializeField] private GameSaveService saveService;
    [SerializeField] private bool persistBalances = true;

    [Header("Стартовые балансы")]
    [Min(0)]
    [SerializeField] private int startingSleepAmber = 100;
    [Min(0)]
    [SerializeField] private int startingPureLight = 0;

    private readonly Dictionary<CurrencyType, int> balances = new();
    private ISaveService activeSaveService;
    private bool isInitialized;

    public event Action<CurrencyType, int> OnBalanceChanged;

    private void Awake()
    {
        EnsureInitialized();
    }

    public void SetSaveService(ISaveService service)
    {
        activeSaveService = service;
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
        SaveBalances();
        OnBalanceChanged?.Invoke(type, next);
        return true;
    }

    public void AddCurrency(CurrencyType type, int amount)
    {
        if (amount <= 0) return;

        EnsureInitialized();
        var next = GetBalance(type) + amount;
        balances[type] = next;
        SaveBalances();
        OnBalanceChanged?.Invoke(type, next);
    }

    [ContextMenu("Debug: Сбросить балансы к стартовым")]
    public void ResetBalances()
    {
        ResolveSaveService()?.Delete(SaveKey);
        ApplyStartingBalances();
        isInitialized = true;

        foreach (var pair in balances)
            OnBalanceChanged?.Invoke(pair.Key, pair.Value);
    }

    private void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        ApplyStartingBalances();
        LoadBalances();
    }

    private void ApplyStartingBalances()
    {
        balances[CurrencyType.SleepAmber] = Mathf.Max(0, startingSleepAmber);
        balances[CurrencyType.PureLight] = Mathf.Max(0, startingPureLight);
    }

    private void LoadBalances()
    {
        var service = ResolveSaveService();
        if (!persistBalances || service == null) return;

        if (!service.TryLoad<CurrencySaveData>(SaveKey, out var saveData) || saveData == null)
            return;

        if (saveData.version != CurrentSaveVersion)
        {
            Debug.LogWarning($"[CurrencyManager] Несовместимая версия сохранения валют ({saveData.version} != {CurrentSaveVersion}). Используются стартовые балансы.", this);
            return;
        }

        if (saveData.entries == null) return;

        for (var i = 0; i < saveData.entries.Count; i++)
        {
            var entry = saveData.entries[i];
            balances[entry.type] = Mathf.Max(0, entry.amount);
        }
    }

    private void SaveBalances()
    {
        var service = ResolveSaveService();
        if (!persistBalances || service == null) return;

        var saveData = new CurrencySaveData { version = CurrentSaveVersion };
        foreach (var pair in balances)
            saveData.entries.Add(new CurrencySaveEntry(pair.Key, pair.Value));

        service.Save(SaveKey, saveData);
    }

    private ISaveService ResolveSaveService() => activeSaveService ?? saveService;
}